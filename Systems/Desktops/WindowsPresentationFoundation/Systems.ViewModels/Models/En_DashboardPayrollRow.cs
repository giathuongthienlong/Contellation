// Thêm mới: Thực thể dòng tóm tắt Kỳ lương & KPI theo đơn vị trên Dashboard 01.2.
using Systems.Interfaces;
using Systems.Interfaces.Enums;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Dòng tổng hợp quỹ lương, bảo hiểm, thuế TNCN và KPI trung bình theo đơn vị.
    /// </summary>
    public sealed class En_DashboardPayrollRow : In_DashboardPayrollRow
    {
        public string UnitName { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public string GrossSalaryText { get; set; } = "0 đ";
        public string InsuranceText { get; set; } = "0 đ";
        public string PitText { get; set; } = "0 đ";
        public string AvgKpiText { get; set; } = "—";
        public string StatusText { get; set; } = "Đang tính";
        public E_BadgeStatusKind StatusKind { get; set; } = E_BadgeStatusKind.Info;
    }
}
