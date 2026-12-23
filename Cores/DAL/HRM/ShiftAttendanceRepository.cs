// Thêm mới: Repository tầng DAL cho phân hệ 2 (Ca làm việc gồm Part-time/Ca gãy, phân ca, chấm công, nghỉ phép và tăng ca).
using System.Data;
using DTO.HRM;

namespace DAL.HRM
{
    public interface In_ShiftAttendanceRepository
    {
        Task<List<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<WorkShiftDto>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(EmployeeShiftScheduleDto request, string? updatedBy, CancellationToken ct = default);
        Task<long> CheckInAsync(AttendanceCheckRequestDto request, DateTime checkInTime, string? updatedBy, CancellationToken ct = default);
        Task<int> CheckOutAsync(AttendanceCheckRequestDto request, DateTime checkOutTime, string? updatedBy, CancellationToken ct = default);
        Task<List<AttendanceDetailDto>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateLeaveRequestAsync(LeaveRequestDto request, CancellationToken ct = default);
        Task<long> CreateOvertimeRequestAsync(OvertimeRequestDto request, CancellationToken ct = default);
    }

    public sealed class ShiftAttendanceRepository : In_ShiftAttendanceRepository
    {
        private readonly In_HrmDbContext _db;

        public ShiftAttendanceRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [ShiftTypeId], [DisplayName], [Description] FROM [dbo].[ShiftType] WHERE [IsDeleted] = 0 ORDER BY [ShiftTypeId];";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<ShiftTypeDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ShiftTypeDto
                {
                    ShiftTypeId = HrmDataMapper.GetString(r, "ShiftTypeId"),
                    DisplayName = HrmDataMapper.GetString(r, "DisplayName"),
                    Description = HrmDataMapper.GetNullableString(r, "Description")
                });
            }
            return list;
        }

        public async Task<List<WorkShiftDto>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_WorkShiftDetail]
WHERE [IsDeleted] = 0 AND (@ShiftTypeId IS NULL OR [ShiftTypeId] = @ShiftTypeId)
ORDER BY [ShiftTypeId], [ShiftId];";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { ShiftTypeId = shiftTypeId }, ct).ConfigureAwait(false);
            DataTable segDt = await _db.HrmDb.GetDataTableAsync(
                "SELECT [SegmentId], [ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight] FROM [dbo].[WorkShiftSegment] ORDER BY [ShiftId], [SegmentOrder];",
                null, ct).ConfigureAwait(false);

            Dictionary<string, List<WorkShiftSegmentDto>> segMap = new(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow sr in segDt.Rows)
            {
                string sid = HrmDataMapper.GetString(sr, "ShiftId");
                if (!segMap.TryGetValue(sid, out List<WorkShiftSegmentDto>? segs))
                {
                    segs = new List<WorkShiftSegmentDto>();
                    segMap[sid] = segs;
                }
                segs.Add(new WorkShiftSegmentDto
                {
                    SegmentId = HrmDataMapper.GetInt(sr, "SegmentId"),
                    ShiftId = sid,
                    SegmentOrder = HrmDataMapper.GetByte(sr, "SegmentOrder"),
                    StartTime = HrmDataMapper.GetTimeSpan(sr, "StartTime"),
                    EndTime = HrmDataMapper.GetTimeSpan(sr, "EndTime"),
                    IsOvernight = HrmDataMapper.GetBool(sr, "IsOvernight")
                });
            }

            List<WorkShiftDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                string sid = HrmDataMapper.GetString(r, "ShiftId");
                list.Add(new WorkShiftDto
                {
                    ShiftId = sid,
                    ShiftCode = HrmDataMapper.GetString(r, "ShiftCode"),
                    ShiftName = HrmDataMapper.GetString(r, "ShiftName"),
                    ShiftTypeId = HrmDataMapper.GetString(r, "ShiftTypeId"),
                    ShiftTypeName = HrmDataMapper.GetString(r, "ShiftTypeName"),
                    StartTime = HrmDataMapper.GetTimeSpan(r, "StartTime"),
                    EndTime = HrmDataMapper.GetTimeSpan(r, "EndTime"),
                    StandardHours = HrmDataMapper.GetDecimal(r, "StandardHours"),
                    WorkDayCredit = HrmDataMapper.GetDecimal(r, "WorkDayCredit"),
                    GraceLateMinutes = HrmDataMapper.GetInt(r, "GraceLateMinutes"),
                    GraceEarlyMinutes = HrmDataMapper.GetInt(r, "GraceEarlyMinutes"),
                    IsOvernight = HrmDataMapper.GetBool(r, "IsOvernight"),
                    NightShiftBonusRate = HrmDataMapper.GetDecimal(r, "NightShiftBonusRate"),
                    SegmentCount = HrmDataMapper.GetInt(r, "SegmentCount"),
                    SegmentTimes = HrmDataMapper.GetNullableString(r, "SegmentTimes"),
                    Segments = segMap.TryGetValue(sid, out List<WorkShiftSegmentDto>? found) ? found : new List<WorkShiftSegmentDto>()
                });
            }
            return list;
        }

        public async Task<long> CreateScheduleAsync(EmployeeShiftScheduleDto request, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[EmployeeShiftSchedule] ([IdEmployee], [ShiftId], [WorkDate], [IsDayOff], [Note], [UpdateBy])
OUTPUT INSERTED.[ScheduleId]
VALUES (@IdEmployee, @ShiftId, @WorkDate, @IsDayOff, @Note, @UpdateBy);";

            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                request.IdEmployee,
                request.ShiftId,
                WorkDate = request.WorkDate.Date,
                request.IsDayOff,
                request.Note,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<long> CheckInAsync(AttendanceCheckRequestDto request, DateTime checkInTime, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[AttendanceLog] ([IdEmployee], [ShiftId], [WorkDate], [CheckInTime], [CheckInMethod], [AttendanceStatus], [Note], [UpdateBy])
OUTPUT INSERTED.[AttendanceId]
VALUES (@IdEmployee, @ShiftId, @WorkDate, @CheckInTime, @CheckInMethod, 'Present', @Note, @UpdateBy);";

            DateTime workDate = (request.WorkDate ?? checkInTime).Date;
            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                request.IdEmployee,
                request.ShiftId,
                WorkDate = workDate,
                CheckInTime = checkInTime,
                request.CheckInMethod,
                request.Note,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<int> CheckOutAsync(AttendanceCheckRequestDto request, DateTime checkOutTime, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
UPDATE a
SET a.[CheckOutTime] = @CheckOutTime,
    a.[WorkedHours]  = CASE WHEN a.[CheckInTime] IS NOT NULL AND @CheckOutTime > a.[CheckInTime]
                            THEN CAST(ROUND(DATEDIFF(MINUTE, a.[CheckInTime], @CheckOutTime) / 60.0, 2) AS DECIMAL(5,2))
                            ELSE 0 END,
    a.[WorkDayEarned] = ISNULL(ws.[WorkDayCredit], 1.00),
    a.[Note]          = COALESCE(@Note, a.[Note]),
    a.[UpdateTime]    = GETDATE(),
    a.[UpdateBy]      = @UpdateBy
FROM [dbo].[AttendanceLog] a
LEFT JOIN [dbo].[WorkShift] ws ON ws.[ShiftId] = a.[ShiftId]
WHERE a.[IdEmployee] = @IdEmployee
  AND a.[ShiftId] = @ShiftId
  AND a.[WorkDate] = @WorkDate
  AND a.[CheckOutTime] IS NULL;";

            DateTime workDate = (request.WorkDate ?? checkOutTime).Date;
            return await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                request.IdEmployee,
                request.ShiftId,
                WorkDate = workDate,
                CheckOutTime = checkOutTime,
                request.Note,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<List<AttendanceDetailDto>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_AttendanceDetail]
WHERE (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee)
  AND (@FromDate IS NULL OR [WorkDate] >= @FromDate)
  AND (@ToDate IS NULL OR [WorkDate] <= @ToDate)
ORDER BY [WorkDate] DESC, [AttendanceId] DESC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { IdEmployee = employeeId, FromDate = fromDate?.Date, ToDate = toDate?.Date }, ct).ConfigureAwait(false);
            List<AttendanceDetailDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new AttendanceDetailDto
                {
                    AttendanceId = HrmDataMapper.GetLong(r, "AttendanceId"),
                    WorkDate = HrmDataMapper.GetDateTime(r, "WorkDate"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    EmployeeName = HrmDataMapper.GetString(r, "EmployeeName"),
                    DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
                    ShiftId = HrmDataMapper.GetString(r, "ShiftId"),
                    ShiftCode = HrmDataMapper.GetString(r, "ShiftCode"),
                    ShiftName = HrmDataMapper.GetString(r, "ShiftName"),
                    ShiftTypeName = HrmDataMapper.GetString(r, "ShiftTypeName"),
                    ShiftSegmentTimes = HrmDataMapper.GetNullableString(r, "ShiftSegmentTimes"),
                    CheckInTime = HrmDataMapper.GetNullableDateTime(r, "CheckInTime"),
                    CheckOutTime = HrmDataMapper.GetNullableDateTime(r, "CheckOutTime"),
                    CheckInMethod = HrmDataMapper.GetString(r, "CheckInMethod"),
                    LateMinutes = HrmDataMapper.GetInt(r, "LateMinutes"),
                    EarlyLeaveMinutes = HrmDataMapper.GetInt(r, "EarlyLeaveMinutes"),
                    WorkedHours = HrmDataMapper.GetDecimal(r, "WorkedHours"),
                    OvertimeHours = HrmDataMapper.GetDecimal(r, "OvertimeHours"),
                    OvertimeType = HrmDataMapper.GetNullableString(r, "OvertimeType"),
                    WorkDayEarned = HrmDataMapper.GetDecimal(r, "WorkDayEarned"),
                    AttendanceStatus = HrmDataMapper.GetString(r, "AttendanceStatus"),
                    Note = HrmDataMapper.GetNullableString(r, "Note")
                });
            }
            return list;
        }

        public async Task<long> CreateLeaveRequestAsync(LeaveRequestDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[LeaveRequest] ([IdEmployee], [LeaveTypeId], [FromDate], [ToDate], [TotalDays], [Reason])
OUTPUT INSERTED.[LeaveRequestId]
VALUES (@IdEmployee, @LeaveTypeId, @FromDate, @ToDate, @TotalDays, @Reason);";

            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                request.IdEmployee,
                request.LeaveTypeId,
                FromDate = request.FromDate.Date,
                ToDate = request.ToDate.Date,
                request.TotalDays,
                request.Reason
            }, ct).ConfigureAwait(false);
        }

        public async Task<long> CreateOvertimeRequestAsync(OvertimeRequestDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[OvertimeRequest] ([IdEmployee], [WorkDate], [FromTime], [ToTime], [OvertimeHours], [OvertimeType], [IsNightOvertime], [Reason])
OUTPUT INSERTED.[OvertimeRequestId]
VALUES (@IdEmployee, @WorkDate, @FromTime, @ToTime, @OvertimeHours, @OvertimeType, @IsNightOvertime, @Reason);";

            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                request.IdEmployee,
                WorkDate = request.WorkDate.Date,
                request.FromTime,
                request.ToTime,
                request.OvertimeHours,
                request.OvertimeType,
                request.IsNightOvertime,
                request.Reason
            }, ct).ConfigureAwait(false);
        }
    }
}
