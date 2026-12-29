// Thêm mới: Interface chi tiết chấm công mở rộng ánh xạ từ [vw_AttendanceDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceDetail
    {
        long AttendanceId { get; set; }
        DateTime WorkDate { get; set; }
        string IdEmployee { get; set; }
        string EmployeeName { get; set; }
        string? DepartmentName { get; set; }
        string ShiftId { get; set; }
        string ShiftCode { get; set; }
        string ShiftName { get; set; }
        string ShiftTypeName { get; set; }
        string? ShiftSegmentTimes { get; set; }
        DateTime? CheckInTime { get; set; }
        DateTime? CheckOutTime { get; set; }
        string CheckInMethod { get; set; }
        int LateMinutes { get; set; }
        int EarlyLeaveMinutes { get; set; }
        decimal WorkedHours { get; set; }
        decimal OvertimeHours { get; set; }
        string? OvertimeType { get; set; }
        decimal WorkDayEarned { get; set; }
        string AttendanceStatus { get; set; }
        string? Note { get; set; }
    }
}
