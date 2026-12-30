// Thay đổi: Chuyển toàn bộ ShiftAttendanceRepository sang sử dụng bộ sinh truy vấn tự động In_SqlExecute (không viết tay SQL).
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class ShiftAttendanceRepository : In_ShiftAttendanceRepository
    {
        private readonly In_HrmDbContext _db;

        public ShiftAttendanceRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_ShiftType, En_ShiftType>(new SqlQueryFilter { OrderBy = nameof(En_ShiftType.ShiftTypeId) }, ct);

        public async Task<List<In_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_WorkShift.ShiftId) };
            if (!string.IsNullOrWhiteSpace(shiftTypeId))
                filter.Equals[nameof(En_WorkShift.ShiftTypeId)] = shiftTypeId.Trim();

            List<In_WorkShift> shifts = await _db.HrmDb.SelectAsync<In_WorkShift, En_WorkShift>(filter, ct).ConfigureAwait(false);
            if (shifts.Count == 0) return shifts;

            List<In_WorkShiftSegment> allSegments = await _db.HrmDb.SelectAsync<In_WorkShiftSegment, En_WorkShiftSegment>(
                new SqlQueryFilter { OrderBy = nameof(En_WorkShiftSegment.SegmentOrder) }, ct).ConfigureAwait(false);

            var byShift = allSegments.GroupBy(s => s.ShiftId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            foreach (In_WorkShift s in shifts)
            {
                if (byShift.TryGetValue(s.ShiftId, out List<In_WorkShiftSegment>? segs))
                    s.Segments = segs;
            }
            return shifts;
        }

        // Thêm mới: Tạo ca làm việc mới và các khung giờ ca gãy bằng In_SqlExecute.InsertAsync (không viết tay SQL).
        public async Task<string> CreateWorkShiftAsync(In_WorkShift shift, CancellationToken ct = default)
        {
            En_WorkShift entity = shift is En_WorkShift c ? c : ObjectMapper.MapObjectToClass<En_WorkShift>(shift);
            if (string.IsNullOrWhiteSpace(entity.ShiftId))
            {
                string raw = string.IsNullOrWhiteSpace(entity.ShiftCode) ? "SH" + DateTime.UtcNow.Ticks.ToString().Substring(12) : entity.ShiftCode.Trim().ToUpperInvariant();
                entity.ShiftId = raw.Length > 10 ? raw.Substring(0, 10) : raw;
            }
            await _db.HrmDb.InsertAsync(entity, ct).ConfigureAwait(false);

            if (shift.Segments is { Count: > 0 })
            {
                byte order = 1;
                foreach (In_WorkShiftSegment seg in shift.Segments)
                {
                    En_WorkShiftSegment segEntity = new()
                    {
                        ShiftId = entity.ShiftId,
                        SegmentOrder = seg.SegmentOrder > 0 ? seg.SegmentOrder : order,
                        StartTime = seg.StartTime,
                        EndTime = seg.EndTime,
                        IsOvernight = seg.IsOvernight
                    };
                    await _db.HrmDb.InsertAsync(segEntity, ct).ConfigureAwait(false);
                    order++;
                }
            }
            return entity.ShiftId;
        }

        // Thêm mới: Lấy danh sách phân ca nhân sự lọc theo nhân viên và khoảng ngày, tự động lọc CompanyId theo phạm vi công ty.
        public Task<List<In_EmployeeShiftSchedule>> GetSchedulesAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_EmployeeShiftSchedule.WorkDate), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId))
                filter.Equals[nameof(En_EmployeeShiftSchedule.IdEmployee)] = employeeId.Trim();
            if (fromDate.HasValue)
                filter.GreaterThanOrEqual[nameof(En_EmployeeShiftSchedule.WorkDate)] = fromDate.Value.Date;
            if (toDate.HasValue)
                filter.LessThanOrEqual[nameof(En_EmployeeShiftSchedule.WorkDate)] = toDate.Value.Date;
            return _db.HrmDb.SelectAsync<In_EmployeeShiftSchedule, En_EmployeeShiftSchedule>(filter, ct);
        }

        public Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, string? updatedBy, CancellationToken ct = default)
        {
            En_EmployeeShiftSchedule entity = request is En_EmployeeShiftSchedule c ? c : ObjectMapper.MapObjectToClass<En_EmployeeShiftSchedule>(request);
            entity.UpdateBy = updatedBy;
            entity.IsDeleted = false;
            return _db.HrmDb.InsertAndGetIdentityAsync<En_EmployeeShiftSchedule, long>(entity, ct);
        }

        public async Task<long> CheckInAsync(In_AttendanceCheckRequest request, DateTime checkInTime, string? updatedBy, CancellationToken ct = default)
        {
            DateTime workDate = (request.WorkDate ?? checkInTime).Date;
            In_WorkShift? shift = await _db.HrmDb.SelectByIdAsync<In_WorkShift, En_WorkShift>(request.ShiftId, useView: true, ct: ct).ConfigureAwait(false);

            int lateMinutes = 0;
            if (shift is not null)
            {
                DateTime shiftStart = workDate.Add(shift.StartTime);
                int diff = (int)(checkInTime - shiftStart).TotalMinutes;
                lateMinutes = diff > shift.GraceLateMinutes ? diff : 0;
            }

            var log = new En_AttendanceLog
            {
                IdEmployee = request.IdEmployee,
                ShiftId = request.ShiftId,
                WorkDate = workDate,
                CheckInTime = checkInTime,
                CheckInMethod = request.CheckInMethod,
                LateMinutes = lateMinutes,
                AttendanceStatus = lateMinutes > 0 ? "Late" : "Present",
                Note = request.Note,
                UpdateBy = updatedBy,
                UpdateTime = DateTime.Now,
                IsDeleted = false
            };
            return await _db.HrmDb.InsertAndGetIdentityAsync<En_AttendanceLog, long>(log, ct).ConfigureAwait(false);
        }

        public async Task<int> CheckOutAsync(In_AttendanceCheckRequest request, DateTime checkOutTime, string? updatedBy, CancellationToken ct = default)
        {
            DateTime workDate = (request.WorkDate ?? checkOutTime).Date;
            var filter = new SqlQueryFilter { OrderBy = nameof(En_AttendanceLog.AttendanceId), OrderDescending = true };
            filter.Equals[nameof(En_AttendanceLog.IdEmployee)] = request.IdEmployee;
            filter.Equals[nameof(En_AttendanceLog.ShiftId)] = request.ShiftId;
            filter.Equals[nameof(En_AttendanceLog.WorkDate)] = workDate;

            List<En_AttendanceLog> logs = await _db.HrmDb.SelectAsync<En_AttendanceLog>(filter, ct).ConfigureAwait(false);
            En_AttendanceLog? log = logs.FirstOrDefault();
            if (log is null) return 0;

            In_WorkShift? shift = await _db.HrmDb.SelectByIdAsync<In_WorkShift, En_WorkShift>(request.ShiftId, useView: true, ct: ct).ConfigureAwait(false);
            decimal workedHours = log.CheckInTime.HasValue
                ? Math.Max(0m, Math.Round((decimal)(checkOutTime - log.CheckInTime.Value).TotalHours, 2))
                : 0m;
            decimal stdHours = shift?.StandardHours > 0 ? shift.StandardHours : 8m;
            decimal credit = shift?.WorkDayCredit > 0 ? shift.WorkDayCredit : 1m;
            decimal earned = Math.Round(Math.Min(1m, workedHours / stdHours) * credit, 2);

            log.CheckOutTime = checkOutTime;
            log.WorkedHours = workedHours;
            log.WorkDayEarned = earned;
            log.Note = request.Note ?? log.Note;
            log.UpdateBy = updatedBy;
            log.UpdateTime = DateTime.Now;
            return await _db.HrmDb.UpdateAsync(log, ct: ct).ConfigureAwait(false);
        }

        public Task<List<In_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_AttendanceDetail.WorkDate), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId))
                filter.Equals[nameof(En_AttendanceDetail.IdEmployee)] = employeeId.Trim();
            if (fromDate.HasValue)
                filter.GreaterThanOrEqual[nameof(En_AttendanceDetail.WorkDate)] = fromDate.Value.Date;
            if (toDate.HasValue)
                filter.LessThanOrEqual[nameof(En_AttendanceDetail.WorkDate)] = toDate.Value.Date;
            return _db.HrmDb.SelectAsync<In_AttendanceDetail, En_AttendanceDetail>(filter, ct);
        }

        public Task<long> CreateLeaveRequestAsync(In_LeaveRequest request, CancellationToken ct = default)
        {
            En_LeaveRequest entity = request is En_LeaveRequest c ? c : ObjectMapper.MapObjectToClass<En_LeaveRequest>(request);
            entity.Status = "Pending";
            entity.IsDeleted = false;
            return _db.HrmDb.InsertAndGetIdentityAsync<En_LeaveRequest, long>(entity, ct);
        }

        public Task<long> CreateOvertimeRequestAsync(In_OvertimeRequest request, CancellationToken ct = default)
        {
            En_OvertimeRequest entity = request is En_OvertimeRequest c ? c : ObjectMapper.MapObjectToClass<En_OvertimeRequest>(request);
            entity.Status = "Pending";
            entity.IsDeleted = false;
            return _db.HrmDb.InsertAndGetIdentityAsync<En_OvertimeRequest, long>(entity, ct);
        }
    }
}
