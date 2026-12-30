// Thêm mới: Thực thể bảng lương tổng hợp nhân sự ánh xạ [vw_PayrollSummary].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("Pay", Schema = "dbo", ViewName = "vw_PayrollSummary")]
    public sealed class En_PayrollSummary : In_PayrollSummary
    {
        [SqlKey]
        // Sửa: View dùng tên PayId, còn bảng gốc dùng tên cột Id.
        [SqlColumn("PayId", TableName = "Id")]
        public string PayId { get; set; } = string.Empty;
        public string? PeriodId { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("EmployeeName", ReadOnly = true, ViewOnly = true)]
        public string EmployeeName { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("DepartmentName", ReadOnly = true, ViewOnly = true)]
        public string? DepartmentName { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("PositionName", ReadOnly = true, ViewOnly = true)]
        public string? PositionName { get; set; }
        public decimal BaseSalary { get; set; }
        public decimal InsuranceSalary { get; set; }
        public decimal TotalWorkDay { get; set; }
        public decimal ActualBasePay { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal Allowance { get; set; }
        public decimal NonTaxableAllowance { get; set; }
        public decimal Bonus { get; set; }
        public decimal KpiBonus { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("KpiScore10", ReadOnly = true, ViewOnly = true)]
        public decimal? KpiScore10 { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("KpiStar5", ReadOnly = true, ViewOnly = true)]
        public decimal? KpiStar5 { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("KpiGrade", ReadOnly = true, ViewOnly = true)]
        public string? KpiGrade { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal SocialInsurance { get; set; }
        public decimal HealthInsurance { get; set; }
        public decimal UnemploymentInsurance { get; set; }
        public decimal PersonalDeduction { get; set; }
        public decimal DependentDeduction { get; set; }
        public decimal TaxableIncome { get; set; }
        public decimal PIT { get; set; }
        public decimal NetSalary { get; set; }
        public string PayrollStatus { get; set; } = string.Empty;
    
        // Thêm mới: Cột CompanyId được bổ sung vào View để bộ sinh truy vấn tự lọc theo phạm vi công ty của request.
        [SqlTenantColumn]
        public string CompanyId { get; set; } = string.Empty;

    }
}
