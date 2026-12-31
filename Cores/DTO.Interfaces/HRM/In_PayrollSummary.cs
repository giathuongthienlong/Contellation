// Thêm mới: Interface bảng lương tổng hợp nhân sự ánh xạ từ [vw_PayrollSummary].
namespace DTO.Interfaces.HRM
{
    public interface In_PayrollSummary
    {
        string PayId { get; set; }
        // Thêm mới: Bổ sung CompanyId để API (.NET 6+) luôn tuần tự hóa phạm vi công ty cho quy tắc chỉ xem công ty con trên WPF.
        string? CompanyId { get; set; }
        string? PeriodId { get; set; }
        string IdEmployee { get; set; }
        string EmployeeName { get; set; }
        string? DepartmentName { get; set; }
        string? PositionName { get; set; }
        decimal BaseSalary { get; set; }
        decimal InsuranceSalary { get; set; }
        decimal TotalWorkDay { get; set; }
        decimal ActualBasePay { get; set; }
        decimal OvertimePay { get; set; }
        decimal Allowance { get; set; }
        decimal NonTaxableAllowance { get; set; }
        decimal Bonus { get; set; }
        decimal KpiBonus { get; set; }
        decimal? KpiScore10 { get; set; }
        decimal? KpiStar5 { get; set; }
        string? KpiGrade { get; set; }
        decimal GrossSalary { get; set; }
        decimal SocialInsurance { get; set; }
        decimal HealthInsurance { get; set; }
        decimal UnemploymentInsurance { get; set; }
        decimal PersonalDeduction { get; set; }
        decimal DependentDeduction { get; set; }
        decimal TaxableIncome { get; set; }
        decimal PIT { get; set; }
        decimal NetSalary { get; set; }
        string PayrollStatus { get; set; }
    }
}
