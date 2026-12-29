// Thêm mới: Thực thể tổng hợp toàn bộ số liệu cho màn hình 01.2 Tổng quan Quản trị Nhân sự.
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Kết quả tổng hợp từ các endpoint API HRM phục vụ hiển thị Dashboard 01.2.
    /// </summary>
    public sealed class En_DashboardSummary : In_DashboardSummary
    {
        public string PeriodLabel { get; set; } = string.Empty;
        public string QuickAlertMessage { get; set; } = string.Empty;
        public bool HasQuickAlert { get; set; }

        public string TotalEmployeesTitle { get; set; } = "TỔNG NHÂN SỰ";
        public string TotalEmployeesValue { get; set; } = "0";
        public string TotalEmployeesSubtext { get; set; } = "Chưa có dữ liệu";

        public string TodayAttendanceValue { get; set; } = "0 / 0";
        public string TodayAttendanceSubtext { get; set; } = "0% đi làm · 0 đi muộn · 0 phép";

        public string ActiveTasksValue { get; set; } = "0";
        public string ActiveTasksSubtext { get; set; } = "0 chờ kiểm thử · TB 0★";

        public string MonthlyViolationsValue { get; set; } = "0 vụ";
        public string MonthlyViolationsSubtext { get; set; } = "0 chờ duyệt · 0 đã xử lý";

        public IReadOnlyList<In_DashboardCompanyStat> CompanyStats { get; set; } = Array.Empty<In_DashboardCompanyStat>();
        public IReadOnlyList<In_DashboardApprovalItem> QuickApprovals { get; set; } = Array.Empty<In_DashboardApprovalItem>();
        public IReadOnlyList<In_DashboardPayrollRow> PayrollRows { get; set; } = Array.Empty<In_DashboardPayrollRow>();
        public string? WarningOrErrorMessage { get; set; }
    }
}
