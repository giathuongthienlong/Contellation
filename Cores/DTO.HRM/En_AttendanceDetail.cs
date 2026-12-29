// Thêm mới: Thực thể chi tiết chấm công ánh xạ [vw_AttendanceDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("AttendanceLog", Schema = "dbo", ViewName = "vw_AttendanceDetail")]
    public sealed class En_AttendanceDetail : In_AttendanceDetail
    {
        [SqlKey]
        public long AttendanceId { get; set; }
        public DateTime WorkDate { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        [SqlColumn("EmployeeName", ReadOnly = true)]
        public string EmployeeName { get; set; } = string.Empty;
        [SqlColumn("DepartmentName", ReadOnly = true)]
        public string? DepartmentName { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        [SqlColumn("ShiftCode", ReadOnly = true)]
        public string ShiftCode { get; set; } = string.Empty;
        [SqlColumn("ShiftName", ReadOnly = true)]
        public string ShiftName { get; set; } = string.Empty;
        [SqlColumn("ShiftTypeName", ReadOnly = true)]
        public string ShiftTypeName { get; set; } = string.Empty;
        [SqlColumn("ShiftSegmentTimes", ReadOnly = true)]
        public string? ShiftSegmentTimes { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string CheckInMethod { get; set; } = string.Empty;
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal OvertimeHours { get; set; }
        [SqlColumn("OvertimeType", ReadOnly = true)]
        public string? OvertimeType { get; set; }
        public decimal WorkDayEarned { get; set; }
        public string AttendanceStatus { get; set; } = string.Empty;
        public string? Note { get; set; }
    }
}
