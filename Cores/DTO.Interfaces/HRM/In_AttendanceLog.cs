// Thêm mới: Interface bản ghi nhật ký chấm công ánh xạ trực tiếp bảng [AttendanceLog] phục vụ bộ sinh SQL tự động.
namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceLog
    {
        long AttendanceId { get; set; }
        string IdEmployee { get; set; }
        string ShiftId { get; set; }
        DateTime WorkDate { get; set; }
        DateTime? CheckInTime { get; set; }
        DateTime? CheckOutTime { get; set; }
        string CheckInMethod { get; set; }
        int LateMinutes { get; set; }
        int EarlyLeaveMinutes { get; set; }
        decimal WorkedHours { get; set; }
        decimal OvertimeHours { get; set; }
        decimal WorkDayEarned { get; set; }
        string AttendanceStatus { get; set; }
        string? Note { get; set; }
        string? UpdateBy { get; set; }
        DateTime? UpdateTime { get; set; }
        bool IsDeleted { get; set; }
    }
}
