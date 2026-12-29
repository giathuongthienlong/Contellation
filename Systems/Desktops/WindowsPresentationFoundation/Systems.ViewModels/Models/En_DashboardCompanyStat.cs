// Thêm mới: Thực thể dòng phân bổ nhân sự & tỷ lệ đúng giờ theo công ty con trên Dashboard 01.2.
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Dữ liệu thanh tiến độ phân bổ nhân sự và chấm công của từng đơn vị.
    /// </summary>
    public sealed class En_DashboardCompanyStat : In_DashboardCompanyStat
    {
        public string CompanyId { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public double OnTimeRate { get; set; }
        public string SummaryText { get; set; } = string.Empty;
        public double ProgressPercent { get; set; }
        public int BarColorIndex { get; set; }
    }
}
