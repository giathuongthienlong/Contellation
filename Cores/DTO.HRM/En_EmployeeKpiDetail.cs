// Thêm mới: Thực thể chi tiết KPI nhân sự ánh xạ [vw_EmployeeKpiDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("EmployeeKpiSummary", Schema = "dbo", ViewName = "vw_EmployeeKpiDetail")]
    public sealed class En_EmployeeKpiDetail : In_EmployeeKpiDetail
    {
        [SqlKey]
        public long KpiSummaryId { get; set; }
        public string PeriodId { get; set; } = string.Empty;
        [SqlColumn("YearNum", ReadOnly = true)]
        public short YearNum { get; set; }
        [SqlColumn("MonthNum", ReadOnly = true)]
        public byte MonthNum { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        [SqlColumn("EmployeeName", ReadOnly = true)]
        public string EmployeeName { get; set; } = string.Empty;
        [SqlColumn("DepartmentName", ReadOnly = true)]
        public string? DepartmentName { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OnTimeTasks { get; set; }
        public decimal TotalWeight { get; set; }
        public decimal KpiScore10 { get; set; }
        public decimal KpiStar5 { get; set; }
        public string? KpiGrade { get; set; }
        public decimal KpiBonusRate { get; set; }
        public decimal KpiBonusAmount { get; set; }
        public DateTime CalculatedAt { get; set; }
    }
}
