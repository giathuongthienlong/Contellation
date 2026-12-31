// Thêm mới: Interface DTO tổng hợp thông tin cá nhân, phép năm còn lại, số ngày công đã chấm cho Mobile.
namespace DTO.Interfaces.HRM
{
    public interface In_MobileAttendanceSummary
    {
        string EmployeeId { get; set; }
        string FullName { get; set; }
        string CompanyId { get; set; }
        string? DepartmentName { get; set; }
        string? PositionName { get; set; }
        string? Email { get; set; }
        string? Phone { get; set; }
        decimal RemainingAnnualLeaveDays { get; set; }
        decimal UsedAnnualLeaveDays { get; set; }
        decimal AttendedWorkDaysThisMonth { get; set; }
        int AttendanceRecordsThisMonth { get; set; }
        DateTime? TodayCheckInTime { get; set; }
        DateTime? TodayCheckOutTime { get; set; }
        string TodayStatus { get; set; }
        int ViolationCount { get; set; }
        int RewardCount { get; set; }
        int AssignedTaskCount { get; set; }
    }
}
