// Thêm mới: DTO tổng hợp thông tin cá nhân, phép năm còn lại, số ngày công đã chấm cho Mobile.
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    public sealed class En_MobileAttendanceSummary : In_MobileAttendanceSummary
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public string? PositionName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public decimal RemainingAnnualLeaveDays { get; set; }
        public decimal UsedAnnualLeaveDays { get; set; }
        public decimal AttendedWorkDaysThisMonth { get; set; }
        public int AttendanceRecordsThisMonth { get; set; }
        public DateTime? TodayCheckInTime { get; set; }
        public DateTime? TodayCheckOutTime { get; set; }
        public string TodayStatus { get; set; } = "Chưa chấm công";
        public int ViolationCount { get; set; }
        public int RewardCount { get; set; }
        public int AssignedTaskCount { get; set; }
    }
}
