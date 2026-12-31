// Thêm mới: Service xử lý phiên QR đăng nhập Desktop (90s single-use), QR chấm công xoay vòng (45s / xoay 30s), chấm công Wi-Fi/Kiosk và tổng hợp Mobile.
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using BLL.Interfaces.HRM;
using Contellation.Genaral.QRCoder;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.HRM;
using System.Security.Cryptography;

namespace BLL.HRM
{
    public sealed class QrAttendanceService : In_QrAttendanceService
    {
        private const int DesktopLoginQrLifetimeSeconds = 90;
        private const int CheckInQrLifetimeSeconds = 45;
        private const int CheckInQrRotateSeconds = 30;

        private readonly In_QrSessionTokenRepository _qrRepo;
        private readonly In_AuthService _authService;
        private readonly In_CompanyWifiRuleService _wifiService;
        private readonly In_ShiftAttendanceRepository _shiftRepo;
        private readonly In_EmployeeRepository _employeeRepo;
        private readonly In_EmployeeLeaveBalanceRepository _leaveBalanceRepo;
        private readonly In_EmployeeViolationRepository _violationRepo;
        private readonly In_EmployeeRewardRepository _rewardRepo;
        private readonly In_TodoTaskRepository _taskRepo;

        public QrAttendanceService(
            In_QrSessionTokenRepository qrRepo,
            In_AuthService authService,
            In_CompanyWifiRuleService wifiService,
            In_ShiftAttendanceRepository shiftRepo,
            In_EmployeeRepository employeeRepo,
            In_EmployeeLeaveBalanceRepository leaveBalanceRepo,
            In_EmployeeViolationRepository violationRepo,
            In_EmployeeRewardRepository rewardRepo,
            In_TodoTaskRepository taskRepo)
        {
            _qrRepo = qrRepo;
            _authService = authService;
            _wifiService = wifiService;
            _shiftRepo = shiftRepo;
            _employeeRepo = employeeRepo;
            _leaveBalanceRepo = leaveBalanceRepo;
            _violationRepo = violationRepo;
            _rewardRepo = rewardRepo;
            _taskRepo = taskRepo;
        }

        // ==================== A3: QR ĐĂNG NHẬP DESKTOP ====================
        public async Task<object> CreateDesktopLoginQrAsync(In_QrLoginCreateRequest request, CancellationToken ct = default)
        {
            string token = GenerateToken("LGN");
            DateTime now = DateTime.Now;
            DateTime expiresAt = now.AddSeconds(DesktopLoginQrLifetimeSeconds);

            var entity = new En_QrSessionToken
            {
                Id = token,
                CompanyId = string.IsNullOrWhiteSpace(request.RequestedCompanyId) ? "CMP_A" : request.RequestedCompanyId.Trim(),
                Purpose = "DesktopLogin",
                Status = "Pending",
                RequestedCompanyId = string.IsNullOrWhiteSpace(request.RequestedCompanyId) ? null : request.RequestedCompanyId.Trim(),
                ClientInfo = request.ClientInfo,
                CreatedAt = now,
                ExpiresAt = expiresAt,
                UpdateBy = "desktop_qr",
                UpdateTime = now,
                IsDeleted = false
            };

            await _qrRepo.InsertTokenAsync(entity, ct).ConfigureAwait(false);
            string qrPayload = $"CONTELLATION:LOGIN:{token}";
            string qrPngBase64 = QRCodeHelper.ToPngBase64(qrPayload, 8);

            return new
            {
                token,
                qrPayload,
                qrPngBase64,
                expiresAt,
                lifetimeSeconds = DesktopLoginQrLifetimeSeconds
            };
        }

        public async Task<object> PollDesktopLoginQrAsync(string token, string? remoteIp, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new HrmBusinessException("Mã phiên QR không hợp lệ.", 400, "INVALID_QR_TOKEN");

            In_QrSessionToken? session = await _qrRepo.GetByTokenAsync(token.Trim(), ct).ConfigureAwait(false);
            if (session is null || !string.Equals(session.Purpose, "DesktopLogin", StringComparison.OrdinalIgnoreCase))
                return new { status = "Expired", message = "Phiên QR không tồn tại." };

            if (string.Equals(session.Status, "Consumed", StringComparison.OrdinalIgnoreCase))
                return new { status = "Consumed", message = "Phiên QR đã được sử dụng." };

            if (DateTime.Now > session.ExpiresAt)
            {
                if (!string.Equals(session.Status, "Expired", StringComparison.OrdinalIgnoreCase))
                {
                    session.Status = "Expired";
                    session.UpdateTime = DateTime.Now;
                    await _qrRepo.UpdateTokenAsync(session, ct).ConfigureAwait(false);
                }
                return new { status = "Expired", message = "Mã QR đăng nhập đã hết hạn, vui lòng tạo mã mới." };
            }

            if (!string.Equals(session.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                int remaining = Math.Max(0, (int)(session.ExpiresAt - DateTime.Now).TotalSeconds);
                return new { status = "Pending", remainingSeconds = remaining };
            }

            if (!Guid.TryParse(session.ApprovedUserId, out Guid userId) || string.IsNullOrWhiteSpace(session.ApprovedUsername))
                throw new HrmBusinessException("Thông tin phê duyệt QR không hợp lệ.", 400, "INVALID_QR_APPROVAL");

            // Đánh dấu đã tiêu thụ ngay (single-use) trước khi cấp JWT.
            session.Status = "Consumed";
            session.ConsumedAt = DateTime.Now;
            session.UpdateTime = DateTime.Now;
            await _qrRepo.UpdateTokenAsync(session, ct).ConfigureAwait(false);

            string? preferredCompany = !string.IsNullOrWhiteSpace(session.RequestedCompanyId)
                ? session.RequestedCompanyId
                : session.CompanyId;

            In_LoginResponse login = await _authService.IssueLoginForApprovedQrAsync(
                userId,
                session.ApprovedUsername,
                session.ApprovedEmployeeId,
                preferredCompany,
                remoteIp,
                ct).ConfigureAwait(false);

            return new
            {
                status = "Approved",
                login
            };
        }

        public async Task ApproveDesktopLoginQrAsync(HrmJwtPrincipal principal, In_QrApproveRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            string rawToken = ExtractToken(request.Token, "CONTELLATION:LOGIN:");
            In_QrSessionToken? session = await _qrRepo.GetByTokenAsync(rawToken, ct).ConfigureAwait(false);
            if (session is null || !string.Equals(session.Purpose, "DesktopLogin", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Mã QR đăng nhập không tồn tại.", 404, "QR_NOT_FOUND");

            if (!string.Equals(session.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Mã QR này đã được sử dụng hoặc đã hết hạn.", 409, "QR_ALREADY_USED");

            if (DateTime.Now > session.ExpiresAt)
            {
                session.Status = "Expired";
                session.UpdateTime = DateTime.Now;
                await _qrRepo.UpdateTokenAsync(session, ct).ConfigureAwait(false);
                throw new HrmBusinessException("Mã QR đăng nhập đã hết hạn.", 410, "QR_EXPIRED");
            }

            string targetCompany = !string.IsNullOrWhiteSpace(request.CompanyId)
                ? request.CompanyId.Trim()
                : (!string.IsNullOrWhiteSpace(session.RequestedCompanyId) ? session.RequestedCompanyId : principal.ActiveCompanyId);

            // Kiểm tra tài khoản được phép truy cập công ty đích theo luật đa công ty.
            List<En_Company> accessible = await _authService.GetAccessibleCompaniesAsync(principal.UserId, ct).ConfigureAwait(false);
            if (accessible.Count > 0 && !accessible.Any(c => string.Equals(c.Id, targetCompany, StringComparison.OrdinalIgnoreCase)))
                throw new HrmBusinessException($"Tài khoản không có quyền truy cập công ty '{targetCompany}'.", 403, "FORBIDDEN_COMPANY");

            session.Status = "Approved";
            session.CompanyId = targetCompany;
            session.RequestedCompanyId = targetCompany;
            session.ApprovedUserId = principal.UserId.ToString();
            session.ApprovedEmployeeId = principal.EmployeeId;
            session.ApprovedUsername = principal.Username;
            session.ApprovedAt = DateTime.Now;
            session.UpdateBy = principal.Username;
            session.UpdateTime = DateTime.Now;
            await _qrRepo.UpdateTokenAsync(session, ct).ConfigureAwait(false);
        }

        // ==================== B2: QR CHẤM CÔNG XOAY VÒNG & WI-FI / KIOSK ====================
        public async Task<object> IssueCheckInQrAsync(HrmJwtPrincipal principal, CancellationToken ct = default)
        {
            string companyId = principal.ActiveCompanyId;
            string token = GenerateToken("CHK");
            DateTime now = DateTime.Now;
            DateTime expiresAt = now.AddSeconds(CheckInQrLifetimeSeconds);

            var entity = new En_QrSessionToken
            {
                Id = token,
                CompanyId = companyId,
                Purpose = "CheckIn",
                Status = "Pending",
                ClientInfo = $"DesktopCheckInQr:{principal.Username}",
                CreatedAt = now,
                ExpiresAt = expiresAt,
                UpdateBy = principal.Username,
                UpdateTime = now,
                IsDeleted = false
            };

            await _qrRepo.InsertTokenAsync(entity, ct).ConfigureAwait(false);
            string qrPayload = $"CONTELLATION:CHECKIN:{token}";
            string qrPngBase64 = QRCodeHelper.ToPngBase64(qrPayload, 8);

            return new
            {
                token,
                companyId,
                qrPayload,
                qrPngBase64,
                expiresAt,
                lifetimeSeconds = CheckInQrLifetimeSeconds,
                rotateAfterSeconds = CheckInQrRotateSeconds
            };
        }

        public async Task<object> RecordMobileOrKioskPunchAsync(HrmJwtPrincipal principal, In_MobileCheckInRequest request, string? remoteIp, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            string employeeId = await ResolveEmployeeIdForPrincipalAsync(principal, ct).ConfigureAwait(false);
            string? empCompany = await _employeeRepo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
            if (empCompany is null)
                throw new HrmBusinessException($"Không tìm thấy hồ sơ nhân sự '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");

            string mode = request.Mode.Trim();
            string noteSuffix = string.Empty;

            if (string.Equals(mode, "QR", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(request.QrToken))
                    throw new HrmBusinessException("Vui lòng quét mã QR chấm công.", 400, "QR_REQUIRED");

                string rawToken = ExtractToken(request.QrToken, "CONTELLATION:CHECKIN:");
                In_QrSessionToken? qr = await _qrRepo.GetByTokenAsync(rawToken, ct).ConfigureAwait(false);
                if (qr is null || !string.Equals(qr.Purpose, "CheckIn", StringComparison.OrdinalIgnoreCase))
                    throw new HrmBusinessException("Mã QR chấm công không hợp lệ.", 404, "INVALID_CHECKIN_QR");

                if (DateTime.Now > qr.ExpiresAt)
                    throw new HrmBusinessException("Mã QR chấm công đã hết hạn (mã đổi mỗi 30 giây), vui lòng quét lại.", 410, "CHECKIN_QR_EXPIRED");

                if (!string.Equals(qr.CompanyId, empCompany, StringComparison.OrdinalIgnoreCase))
                    throw new HrmBusinessException("Mã QR chấm công không thuộc công ty của bạn.", 403, "QR_COMPANY_MISMATCH");

                noteSuffix = $"QR:{rawToken.Substring(0, Math.Min(10, rawToken.Length))}";
            }
            else if (string.Equals(mode, "Wifi", StringComparison.OrdinalIgnoreCase))
            {
                var (allowed, reason, matchedRule) = await _wifiService.VerifyWifiAsync(empCompany, request.WifiSsid, request.WifiBssid, remoteIp, ct).ConfigureAwait(false);
                if (!allowed)
                    throw new HrmBusinessException(reason, 403, "WIFI_NOT_ALLOWED");
                noteSuffix = $"Wi-Fi:{matchedRule ?? request.WifiSsid ?? remoteIp}";
            }
            else if (string.Equals(mode, "Kiosk", StringComparison.OrdinalIgnoreCase))
            {
                noteSuffix = "Kiosk Desktop";
            }

            return await PerformEmployeePunchAsync(employeeId, empCompany, mode, request.Action, $"{request.Note} [{noteSuffix}]".Trim(), principal.Username, ct).ConfigureAwait(false);
        }

        public async Task<object> RecordKioskLoginPunchAsync(In_KioskPunchRequest request, string? remoteIp, string? userAgent, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            In_LoginResponse login = await _authService.LoginAsync(new En_Login
            {
                UsernameOrEmail = request.UsernameOrEmail,
                Password = request.Password
            }, remoteIp, userAgent, ct).ConfigureAwait(false);

            var principal = new HrmJwtPrincipal
            {
                UserId = login.UserId,
                Username = login.Username,
                EmployeeId = login.EmployeeId,
                ActiveCompanyId = login.ActiveCompanyId,
                AllowedCompanyIds = login.AccessibleCompanies?.Select(c => c.Id).ToList() ?? new List<string> { login.ActiveCompanyId }
            };

            object punchResult = await RecordMobileOrKioskPunchAsync(principal, new En_MobileCheckInRequest
            {
                Mode = "Kiosk",
                Action = request.Action,
                Note = string.IsNullOrWhiteSpace(request.Note) ? "Đăng nhập chấm công Desktop" : request.Note
            }, remoteIp, ct).ConfigureAwait(false);

            return new
            {
                username = login.Username,
                employeeId = principal.EmployeeId,
                activeCompanyId = login.ActiveCompanyId,
                punch = punchResult
            };
        }

        // ==================== B3: TỔNG HỢP CÁ NHÂN CHO MOBILE ====================
        public async Task<In_MobileAttendanceSummary> GetMobileSummaryAsync(HrmJwtPrincipal principal, CancellationToken ct = default)
        {
            string employeeId = await ResolveEmployeeIdForPrincipalAsync(principal, ct).ConfigureAwait(false);
            In_EmployeeProfile? profile = await _employeeRepo.GetEmployeeProfileByIdAsync(employeeId, ct).ConfigureAwait(false);

            string companyId = profile?.CompanyId ?? principal.ActiveCompanyId;
            DateTime today = DateTime.Today;
            DateTime monthStart = new DateTime(today.Year, today.Month, 1);
            DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);

            List<In_AttendanceDetail> monthLogs = await _shiftRepo.GetAttendanceDetailsAsync(employeeId, monthStart, monthEnd, ct).ConfigureAwait(false);
            In_AttendanceDetail? todayLog = monthLogs.FirstOrDefault(x => x.WorkDate.Date == today);

            // Đọc số phép năm còn lại từ bảng EmployeeLeaveBalance
            var leaveFilter = new SqlQueryFilter { PageIndex = 1, PageSize = 10 };
            leaveFilter.Equals[nameof(En_EmployeeLeaveBalance.IdEmployee)] = employeeId;
            leaveFilter.Equals[nameof(En_EmployeeLeaveBalance.LeaveYear)] = today.Year;
            var leaveRes = await _leaveBalanceRepo.GetPagedAsync(leaveFilter, new[] { companyId }, ct).ConfigureAwait(false);
            decimal remainingLeave = leaveRes.Items.Sum(x => x.RemainingDays);
            decimal usedLeave = leaveRes.Items.Sum(x => x.UsedDays);

            // Đếm vi phạm, khen thưởng, công việc được giao
            var violFilter = new SqlQueryFilter { PageIndex = 1, PageSize = 1 };
            violFilter.Equals[nameof(En_EmployeeViolation.IdEmployee)] = employeeId;
            var violRes = await _violationRepo.GetPagedAsync(violFilter, new[] { companyId }, ct).ConfigureAwait(false);

            var rewFilter = new SqlQueryFilter { PageIndex = 1, PageSize = 1 };
            rewFilter.Equals[nameof(En_EmployeeReward.IdEmployee)] = employeeId;
            var rewRes = await _rewardRepo.GetPagedAsync(rewFilter, new[] { companyId }, ct).ConfigureAwait(false);

            List<In_TodoTask> myTasks = await _taskRepo.GetTasksAsync(null, employeeId, null, ct).ConfigureAwait(false);

            string todayStatus = todayLog is null
                ? "Chưa chấm công hôm nay"
                : (todayLog.CheckOutTime.HasValue
                    ? $"Đã chấm đủ vào ({todayLog.CheckInTime:HH:mm}) - ra ({todayLog.CheckOutTime:HH:mm})"
                    : $"Đã chấm vào lúc {todayLog.CheckInTime:HH:mm} (chưa chấm ra)");

            return new En_MobileAttendanceSummary
            {
                EmployeeId = employeeId,
                FullName = profile?.DisplayName ?? principal.Username,
                CompanyId = companyId,
                DepartmentName = profile?.DepartmentName,
                PositionName = profile?.PositionName,
                Email = profile?.WorkEmail ?? profile?.PersonalEmail,
                Phone = profile?.WorkPhone ?? profile?.PersonalPhone,
                RemainingAnnualLeaveDays = remainingLeave,
                UsedAnnualLeaveDays = usedLeave,
                AttendedWorkDaysThisMonth = monthLogs.Sum(x => x.WorkDayEarned > 0 ? x.WorkDayEarned : (x.CheckInTime.HasValue ? 1m : 0m)),
                AttendanceRecordsThisMonth = monthLogs.Count,
                TodayCheckInTime = todayLog?.CheckInTime,
                TodayCheckOutTime = todayLog?.CheckOutTime,
                TodayStatus = todayStatus,
                ViolationCount = violRes.TotalCount,
                RewardCount = rewRes.TotalCount,
                AssignedTaskCount = myTasks.Count
            };
        }

        private async Task<object> PerformEmployeePunchAsync(
            string employeeId,
            string companyId,
            string method,
            string action,
            string? note,
            string actor,
            CancellationToken ct)
        {
            DateTime now = DateTime.Now;
            DateTime today = now.Date;

            List<In_EmployeeShiftSchedule> schedules = await _shiftRepo.GetSchedulesAsync(employeeId, today, today, ct).ConfigureAwait(false);
            string shiftId = schedules.FirstOrDefault()?.ShiftId ?? (await _shiftRepo.GetWorkShiftsAsync(null, ct).ConfigureAwait(false)).FirstOrDefault()?.ShiftId ?? "SH01";

            List<In_AttendanceDetail> todayLogs = await _shiftRepo.GetAttendanceDetailsAsync(employeeId, today, today, ct).ConfigureAwait(false);
            In_AttendanceDetail? latest = todayLogs.OrderByDescending(x => x.AttendanceId).FirstOrDefault();

            // Chống quẹt đúp trong vòng 60 giây
            if (latest is not null)
            {
                DateTime? lastTime = latest.CheckOutTime ?? latest.CheckInTime;
                if (lastTime.HasValue && Math.Abs((now - lastTime.Value).TotalSeconds) < 60)
                {
                    return new
                    {
                        attendanceId = latest.AttendanceId,
                        employeeId,
                        action = "DuplicateIgnored",
                        punchTime = lastTime.Value,
                        method,
                        message = "Bạn vừa chấm công trong vòng 60 giây gần nhất, hệ thống giữ nguyên bản ghi cũ."
                    };
                }
            }

            bool doCheckOut = string.Equals(action, "CheckOut", StringComparison.OrdinalIgnoreCase)
                || (string.Equals(action, "Auto", StringComparison.OrdinalIgnoreCase) && latest is not null && latest.CheckInTime.HasValue && !latest.CheckOutTime.HasValue);

            var req = new En_AttendanceCheckRequest
            {
                IdEmployee = employeeId,
                ShiftId = latest?.ShiftId ?? shiftId,
                WorkDate = today,
                CheckInMethod = method,
                Note = note
            };

            if (doCheckOut)
            {
                int affected = await _shiftRepo.CheckOutAsync(req, now, actor, ct).ConfigureAwait(false);
                if (affected == 0)
                    throw new HrmBusinessException("Chưa có lượt chấm công vào (Check-in) hôm nay để chấm ra.", 404, "CHECKIN_NOT_FOUND");

                return new
                {
                    attendanceId = latest?.AttendanceId ?? 0,
                    employeeId,
                    companyId,
                    action = "CheckOut",
                    punchTime = now,
                    method,
                    message = $"Chấm công RA thành công lúc {now:HH:mm:ss}."
                };
            }

            long attendanceId = await _shiftRepo.CheckInAsync(req, now, actor, ct).ConfigureAwait(false);
            return new
            {
                attendanceId,
                employeeId,
                companyId,
                action = "CheckIn",
                punchTime = now,
                method,
                message = $"Chấm công VÀO thành công lúc {now:HH:mm:ss}."
            };
        }

        private async Task<string> ResolveEmployeeIdForPrincipalAsync(HrmJwtPrincipal principal, CancellationToken ct)
        {
            if (!string.IsNullOrWhiteSpace(principal.EmployeeId))
                return principal.EmployeeId.Trim();

            // Dự phòng cho tài khoản quản trị chưa gắn EmployeeId: lấy nhân sự đầu tiên trong công ty hiện tại.
            List<In_EmployeeProfile> profiles = await _employeeRepo.GetEmployeeProfilesAsync(null, null, ct).ConfigureAwait(false);
            string? fallback = profiles.FirstOrDefault(p => string.Equals(p.CompanyId, principal.ActiveCompanyId, StringComparison.OrdinalIgnoreCase))?.IdEmployee ?? profiles.FirstOrDefault()?.IdEmployee;
            if (!string.IsNullOrWhiteSpace(fallback))
                return fallback;

            throw new HrmBusinessException("Tài khoản chưa được liên kết với hồ sơ nhân sự để chấm công.", 400, "EMPLOYEE_LINK_REQUIRED");
        }

        private static string GenerateToken(string prefix)
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(24);
            string hex = Convert.ToHexString(bytes);
            return $"{prefix}_{hex}";
        }

        private static string ExtractToken(string raw, string prefix)
        {
            string trimmed = raw.Trim();
            if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return trimmed.Substring(prefix.Length).Trim();
            return trimmed;
        }
    }
}
