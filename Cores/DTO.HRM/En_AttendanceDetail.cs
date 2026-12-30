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
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("EmployeeName", ReadOnly = true, ViewOnly = true)]
        public string EmployeeName { get; set; } = string.Empty;
        [SqlColumn("DepartmentName", ReadOnly = true)]
        public string? DepartmentName { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("ShiftCode", ReadOnly = true, ViewOnly = true)]
        public string ShiftCode { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("ShiftName", ReadOnly = true, ViewOnly = true)]
        public string ShiftName { get; set; } = string.Empty;
        [SqlColumn("ShiftTypeName", ReadOnly = true)]
        public string ShiftTypeName { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("ShiftSegmentTimes", ReadOnly = true, ViewOnly = true)]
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
    
        // Thêm mới: Cột CompanyId được bổ sung vào View để bộ sinh truy vấn tự lọc theo phạm vi công ty của request.
        [SqlTenantColumn]
        public string CompanyId { get; set; } = string.Empty;

    }
}
