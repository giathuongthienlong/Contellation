// Thêm mới: Thực thể nhật ký chấm công ánh xạ trực tiếp bảng [AttendanceLog] phục vụ bộ sinh SQL tự động.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("AttendanceLog", Schema = "dbo")]
    public sealed class En_AttendanceLog : In_AttendanceLog
    {
        [SqlKey]
        [SqlIdentity]
        public long AttendanceId { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string ShiftId { get; set; } = string.Empty;
        public DateTime WorkDate { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string CheckInMethod { get; set; } = "Manual";
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal WorkDayEarned { get; set; }
        public string AttendanceStatus { get; set; } = "Present";
        public string? Note { get; set; }
        public string? UpdateBy { get; set; }
        public DateTime? UpdateTime { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    
        // Thêm mới: Cột CompanyId của bảng để bộ sinh truy vấn tự lọc theo phạm vi công ty của request và ép công ty khi thêm mới.
        [SqlTenantColumn]
        public string CompanyId { get; set; } = string.Empty;

    }
}
