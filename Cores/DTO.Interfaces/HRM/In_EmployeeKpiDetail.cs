// Thêm mới: Interface chi tiết KPI nhân sự ánh xạ từ [vw_EmployeeKpiDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeKpiDetail
    {
        long KpiSummaryId { get; set; }
        // Thêm mới: Bổ sung CompanyId để API (.NET 6+) luôn tuần tự hóa phạm vi công ty cho quy tắc chỉ xem công ty con trên WPF.
        string? CompanyId { get; set; }
        string PeriodId { get; set; }
        short YearNum { get; set; }
        byte MonthNum { get; set; }
        string IdEmployee { get; set; }
        string EmployeeName { get; set; }
        string? DepartmentName { get; set; }
        int TotalTasks { get; set; }
        int CompletedTasks { get; set; }
        int OnTimeTasks { get; set; }
        decimal TotalWeight { get; set; }
        decimal KpiScore10 { get; set; }
        decimal KpiStar5 { get; set; }
        string? KpiGrade { get; set; }
        decimal KpiBonusRate { get; set; }
        decimal KpiBonusAmount { get; set; }
        DateTime CalculatedAt { get; set; }
    }
}
