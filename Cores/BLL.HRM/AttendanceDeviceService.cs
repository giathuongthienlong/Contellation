// Thêm mới: Service quản lý máy chấm công, đồng bộ dữ liệu ZKTeco/FileImport, chống trùng và ghi vào bảng AttendanceLog chuẩn (màn hình 03.2).
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.Base;
using DTO.Interfaces.HRM;
using System.Security.Cryptography;
using System.Text;

namespace BLL.HRM
{
    public sealed class AttendanceDeviceService : TenantCrudServiceBase<In_AttendanceDevice, string>, In_AttendanceDeviceService
    {
        private readonly In_AttendanceDeviceRepository _deviceRepo;
        private readonly In_AttendanceDeviceUserMapRepository _mapRepo;
        private readonly In_AttendanceImportLogRepository _importLogRepo;
        private readonly In_AttendanceRawPunchRepository _rawPunchRepo;
        private readonly In_ShiftAttendanceRepository _shiftRepo;
        private readonly In_EmployeeRepository _employeeRepo;
        private readonly IEnumerable<In_AttendanceDeviceAdapter> _adapters;

        protected override string CacheScope => "hrm:attendance-devices";

        public AttendanceDeviceService(
            In_AttendanceDeviceRepository deviceRepo,
            In_AttendanceDeviceUserMapRepository mapRepo,
            In_AttendanceImportLogRepository importLogRepo,
            In_AttendanceRawPunchRepository rawPunchRepo,
            In_ShiftAttendanceRepository shiftRepo,
            In_EmployeeRepository employeeRepo,
            IEnumerable<In_AttendanceDeviceAdapter> adapters,
            In_CacheService cache) : base(deviceRepo, cache)
        {
            _deviceRepo = deviceRepo;
            _mapRepo = mapRepo;
            _importLogRepo = importLogRepo;
            _rawPunchRepo = rawPunchRepo;
            _shiftRepo = shiftRepo;
            _employeeRepo = employeeRepo;
            _adapters = adapters;
        }

        private In_AttendanceDeviceAdapter ResolveAdapter(string protocol)
        {
            In_AttendanceDeviceAdapter? adapter = _adapters.FirstOrDefault(a => string.Equals(a.Protocol, protocol, StringComparison.OrdinalIgnoreCase));
            if (adapter is null)
                throw new HrmBusinessException($"Không hỗ trợ giao thức máy chấm công '{protocol}'.", 400, "UNSUPPORTED_PROTOCOL");
            return adapter;
        }

        public async Task<(bool Success, string Message)> TestConnectionAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default)
        {
            In_AttendanceDevice device = await GetRequiredDeviceAsync(principal, deviceId, ct).ConfigureAwait(false);
            In_AttendanceDeviceAdapter adapter = ResolveAdapter(device.Protocol);
            return await adapter.TestConnectionAsync(device, ct).ConfigureAwait(false);
        }

        public async Task<In_AttendanceImportLog> SyncDeviceAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default)
        {
            In_AttendanceDevice device = await GetRequiredDeviceAsync(principal, deviceId, ct).ConfigureAwait(false);
            HrmTenantGuard.EnsureWritable(device.CompanyId, "Không tìm thấy máy chấm công.", "DEVICE_NOT_FOUND");
            return await ExecuteSyncInternalAsync(device, principal.Username, null, "DeviceSync", $"{device.DeviceName} ({device.IpAddress}:{device.Port})", ct).ConfigureAwait(false);
        }

        public async Task<In_AttendanceImportLog> ImportFileAsync(HrmJwtPrincipal principal, In_AttendanceFileImportRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            In_AttendanceDevice? device = null;
            string companyId = principal.ActiveCompanyId;
            if (!string.IsNullOrWhiteSpace(request.DeviceId))
            {
                device = await GetRequiredDeviceAsync(principal, request.DeviceId, ct).ConfigureAwait(false);
                HrmTenantGuard.EnsureWritable(device.CompanyId, "Không tìm thấy máy chấm công.", "DEVICE_NOT_FOUND");
                companyId = device.CompanyId;
            }
            else
            {
                HrmTenantGuard.EnsureWritable(companyId, "Không có quyền nhập dữ liệu chấm công.", "FORBIDDEN_SUBSIDIARY_WRITE");
            }

            var virtualDevice = device ?? new En_AttendanceDevice
            {
                Id = "FILE_IMPORT",
                CompanyId = companyId,
                DeviceCode = "FILE",
                DeviceName = request.FileName,
                Protocol = "FileImport"
            };

            return await ExecuteSyncInternalAsync(virtualDevice, principal.Username, request.FileContent, "FileImport", request.FileName, ct).ConfigureAwait(false);
        }

        public async Task<List<In_AttendanceDeviceUserMap>> GetUserMapsAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default)
        {
            await GetRequiredDeviceAsync(principal, deviceId, ct).ConfigureAwait(false);
            return await _mapRepo.GetByDeviceAsync(deviceId, ResolveAllowedCompanies(principal), ct).ConfigureAwait(false);
        }

        public async Task<In_AttendanceDeviceUserMap> UpsertUserMapAsync(HrmJwtPrincipal principal, In_AttendanceDeviceUserMap map, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(map);
            In_AttendanceDevice device = await GetRequiredDeviceAsync(principal, map.DeviceId, ct).ConfigureAwait(false);
            HrmTenantGuard.EnsureWritable(device.CompanyId, "Không tìm thấy máy chấm công.", "DEVICE_NOT_FOUND");

            string? empCompany = await _employeeRepo.GetEmployeeCompanyIdAsync(map.IdEmployee, ct).ConfigureAwait(false);
            if (empCompany is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự '{map.IdEmployee}'.", 404, "EMPLOYEE_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(empCompany, $"Không tìm thấy nhân sự '{map.IdEmployee}'.", "EMPLOYEE_NOT_FOUND");

            List<In_AttendanceDeviceUserMap> existing = await _mapRepo.GetByDeviceAsync(map.DeviceId, new[] { device.CompanyId }, ct).ConfigureAwait(false);
            In_AttendanceDeviceUserMap? dup = existing.FirstOrDefault(x => string.Equals(x.DeviceUserId, map.DeviceUserId, StringComparison.OrdinalIgnoreCase));
            if (dup is not null)
            {
                dup.IdEmployee = map.IdEmployee;
                dup.Note = map.Note;
                dup.UpdateBy = principal.Username;
                dup.UpdateTime = DateTime.Now;
                await _mapRepo.UpdateAsync(dup, new[] { device.CompanyId }, ct).ConfigureAwait(false);
                return dup;
            }

            map.CompanyId = device.CompanyId;
            map.UpdateBy = principal.Username;
            map.UpdateTime = DateTime.Now;
            map.IsDeleted = false;
            long id = await _mapRepo.InsertAndGetIdentityAsync(map, ct).ConfigureAwait(false);
            map.Id = id;
            return map;
        }

        public async Task DeleteUserMapAsync(HrmJwtPrincipal principal, long mapId, CancellationToken ct = default)
        {
            In_AttendanceDeviceUserMap? map = await _mapRepo.GetByIdAsync(mapId, ResolveAllowedCompanies(principal), ct: ct).ConfigureAwait(false);
            if (map is null)
                throw new HrmBusinessException("Không tìm thấy ánh xạ mã chấm công.", 404, "MAP_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(map.CompanyId, "Không tìm thấy ánh xạ mã chấm công.", "MAP_NOT_FOUND");
            await _mapRepo.SoftDeleteAsync(mapId, principal.Username, new[] { map.CompanyId }, ct).ConfigureAwait(false);
        }

        public Task<In_PagedResult<In_AttendanceImportLog>> GetImportLogsAsync(HrmJwtPrincipal principal, SqlQueryFilter filter, CancellationToken ct = default)
            => _importLogRepo.GetPagedAsync(filter, ResolveAllowedCompanies(principal), ct);

        public async Task RunScheduledAutoSyncAsync(CancellationToken ct = default)
        {
            List<In_AttendanceDevice> devices = await _deviceRepo.GetAutoSyncDevicesAsync(ct).ConfigureAwait(false);
            DateTime now = DateTime.Now;
            foreach (In_AttendanceDevice dev in devices)
            {
                if (dev.LastSyncAt.HasValue && (now - dev.LastSyncAt.Value).TotalMinutes < Math.Max(1, dev.SyncIntervalMinutes))
                    continue;
                try
                {
                    await ExecuteSyncInternalAsync(dev, "system_autosync", null, "DeviceSync", $"{dev.DeviceName} (Tự động)", ct).ConfigureAwait(false);
                }
                catch
                {
                    // Lỗi đã được ghi lại vào AttendanceImportLog và AttendanceDevice.LastError.
                }
            }
        }

        private async Task<In_AttendanceDevice> GetRequiredDeviceAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct)
        {
            In_AttendanceDevice? device = await _deviceRepo.GetByIdAsync(deviceId, ResolveAllowedCompanies(principal), ct: ct).ConfigureAwait(false);
            if (device is null)
                throw new HrmBusinessException($"Không tìm thấy máy chấm công '{deviceId}'.", 404, "DEVICE_NOT_FOUND");
            return device;
        }

        private async Task<In_AttendanceImportLog> ExecuteSyncInternalAsync(
            In_AttendanceDevice device,
            string actor,
            string? rawFileContent,
            string sourceType,
            string sourceName,
            CancellationToken ct)
        {
            var log = new En_AttendanceImportLog
            {
                CompanyId = device.CompanyId,
                DeviceId = device.Id == "FILE_IMPORT" ? null : device.Id,
                SourceType = sourceType,
                SourceName = sourceName,
                StartedAt = DateTime.Now,
                Status = "Success",
                UpdateBy = actor,
                UpdateTime = DateTime.Now,
                IsDeleted = false
            };

            List<string> errors = new();
            try
            {
                In_AttendanceDeviceAdapter adapter = ResolveAdapter(sourceType == "FileImport" ? "FileImport" : device.Protocol);
                List<In_DevicePunchRecord> punches = await adapter.PullPunchesAsync(device, rawFileContent, ct).ConfigureAwait(false);
                log.TotalRows = punches.Count;

                // Tải bảng ánh xạ DeviceUserId -> IdEmployee cho thiết bị (nếu có) và bảng ca làm việc mặc định
                Dictionary<string, string> userMap = new(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(log.DeviceId))
                {
                    List<In_AttendanceDeviceUserMap> maps = await _mapRepo.GetByDeviceAsync(log.DeviceId, new[] { device.CompanyId }, ct).ConfigureAwait(false);
                    foreach (In_AttendanceDeviceUserMap m in maps)
                        userMap[m.DeviceUserId] = m.IdEmployee;
                }

                List<In_WorkShift> shifts = await _shiftRepo.GetWorkShiftsAsync(null, ct).ConfigureAwait(false);
                string defaultShiftId = shifts.FirstOrDefault()?.ShiftId ?? "SH01";

                // Lưu log sơ bộ để có ImportLogId gắn cho AttendanceRawPunch
                log.Id = await _importLogRepo.InsertAndGetIdentityAsync(log, ct).ConfigureAwait(false);

                foreach (In_DevicePunchRecord punch in punches.OrderBy(p => p.PunchTime))
                {
                    string punchHash = ComputePunchHash(device.CompanyId, log.DeviceId ?? "FILE", punch.DeviceUserId, punch.PunchTime, punch.PunchState);
                    if (await _rawPunchRepo.ExistsByHashAsync(device.CompanyId, punchHash, ct).ConfigureAwait(false))
                    {
                        log.DuplicateRows++;
                        continue;
                    }

                    // Ánh xạ sang IdEmployee: ưu tiên bảng AttendanceDeviceUserMap, dự phòng kiểm tra trùng trực tiếp IdEmployee trong công ty.
                    string? employeeId = userMap.TryGetValue(punch.DeviceUserId, out string? mapped) ? mapped : null;
                    if (employeeId is null)
                    {
                        string? directCompany = await _employeeRepo.GetEmployeeCompanyIdAsync(punch.DeviceUserId, ct).ConfigureAwait(false);
                        if (string.Equals(directCompany, device.CompanyId, StringComparison.OrdinalIgnoreCase))
                            employeeId = punch.DeviceUserId;
                    }

                    if (string.IsNullOrWhiteSpace(employeeId))
                    {
                        log.FailedRows++;
                        if (errors.Count < 30)
                            errors.Add($"Chưa ánh xạ mã chấm công '{punch.DeviceUserId}' lúc {punch.PunchTime:dd/MM/yyyy HH:mm:ss}.");
                        continue;
                    }

                    try
                    {
                        long attendanceId = await ApplyPunchToAttendanceLogAsync(device.CompanyId, employeeId, defaultShiftId, punch, sourceType == "FileImport" ? "FileImport" : "Biometric", actor, ct).ConfigureAwait(false);
                        var raw = new En_AttendanceRawPunch
                        {
                            CompanyId = device.CompanyId,
                            DeviceId = log.DeviceId,
                            DeviceUserId = punch.DeviceUserId,
                            IdEmployee = employeeId,
                            PunchTime = punch.PunchTime,
                            PunchState = punch.PunchState,
                            VerifyMode = punch.VerifyMode,
                            PunchHash = punchHash,
                            ImportLogId = log.Id,
                            AttendanceId = attendanceId,
                            UpdateBy = actor,
                            UpdateTime = DateTime.Now,
                            IsDeleted = false
                        };
                        await _rawPunchRepo.InsertAndGetIdentityAsync(raw, ct).ConfigureAwait(false);
                        log.ImportedRows++;
                    }
                    catch (Exception rowEx)
                    {
                        log.FailedRows++;
                        if (errors.Count < 30)
                            errors.Add($"Lỗi ghi công NV '{employeeId}' lúc {punch.PunchTime:dd/MM/yyyy HH:mm}: {rowEx.Message}");
                    }
                }

                log.FinishedAt = DateTime.Now;
                log.Status = log.FailedRows == 0 ? "Success" : (log.ImportedRows > 0 ? "Partial" : "Failed");
                log.ErrorSummary = errors.Count > 0 ? string.Join(Environment.NewLine, errors) : null;
                await _importLogRepo.UpdateAsync(log, new[] { device.CompanyId }, ct).ConfigureAwait(false);

                if (log.DeviceId is not null)
                {
                    device.LastSyncAt = log.FinishedAt;
                    device.LastSyncStatus = log.Status;
                    device.LastError = log.ErrorSummary?.Length > 480 ? log.ErrorSummary.Substring(0, 480) : log.ErrorSummary;
                    device.UpdateBy = actor;
                    device.UpdateTime = DateTime.Now;
                    await _deviceRepo.UpdateAsync(device, new[] { device.CompanyId }, ct).ConfigureAwait(false);
                }

                return log;
            }
            catch (Exception ex)
            {
                log.FinishedAt = DateTime.Now;
                log.Status = "Failed";
                log.ErrorSummary = ex.Message;
                if (log.Id > 0)
                    await _importLogRepo.UpdateAsync(log, new[] { device.CompanyId }, ct).ConfigureAwait(false);
                else
                    log.Id = await _importLogRepo.InsertAndGetIdentityAsync(log, ct).ConfigureAwait(false);

                if (log.DeviceId is not null)
                {
                    device.LastSyncAt = log.FinishedAt;
                    device.LastSyncStatus = "Failed";
                    device.LastError = ex.Message.Length > 480 ? ex.Message.Substring(0, 480) : ex.Message;
                    device.UpdateBy = actor;
                    device.UpdateTime = DateTime.Now;
                    await _deviceRepo.UpdateAsync(device, new[] { device.CompanyId }, ct).ConfigureAwait(false);
                }
                return log;
            }
        }

        private async Task<long> ApplyPunchToAttendanceLogAsync(
            string companyId,
            string employeeId,
            string defaultShiftId,
            In_DevicePunchRecord punch,
            string method,
            string actor,
            CancellationToken ct)
        {
            DateTime workDate = punch.PunchTime.Date;
            List<In_EmployeeShiftSchedule> schedules = await _shiftRepo.GetSchedulesAsync(employeeId, workDate, workDate, ct).ConfigureAwait(false);
            string shiftId = schedules.FirstOrDefault()?.ShiftId ?? defaultShiftId;

            List<In_AttendanceDetail> existingToday = await _shiftRepo.GetAttendanceDetailsAsync(employeeId, workDate, workDate, ct).ConfigureAwait(false);
            In_AttendanceDetail? openRecord = existingToday.FirstOrDefault(x => x.CheckInTime.HasValue && !x.CheckOutTime.HasValue);

            var req = new En_AttendanceCheckRequest
            {
                IdEmployee = employeeId,
                ShiftId = shiftId,
                WorkDate = workDate,
                CheckInMethod = method,
                Note = $"Đồng bộ từ {punch.VerifyMode} ({punch.PunchTime:HH:mm:ss})"
            };

            bool isCheckOut = string.Equals(punch.PunchState, "CheckOut", StringComparison.OrdinalIgnoreCase)
                || (string.Equals(punch.PunchState, "Auto", StringComparison.OrdinalIgnoreCase) && openRecord is not null);

            if (isCheckOut && openRecord is not null)
            {
                req.ShiftId = openRecord.ShiftId;
                await _shiftRepo.CheckOutAsync(req, punch.PunchTime, actor, ct).ConfigureAwait(false);
                return openRecord.AttendanceId;
            }

            return await _shiftRepo.CheckInAsync(req, punch.PunchTime, actor, ct).ConfigureAwait(false);
        }

        private static string ComputePunchHash(string companyId, string deviceId, string deviceUserId, DateTime punchTime, string punchState)
        {
            string raw = $"{companyId}|{deviceId}|{deviceUserId}|{punchTime:yyyyMMddHHmmss}|{punchState}";
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes);
        }
    }
}
