// Thêm mới: Interface hợp đồng lao động (hỗ trợ vòng đời và cảnh báo gia hạn).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmploymentContract : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string ContractNumber { get; set; }
        string ContractType { get; set; }
        DateTime StartDate { get; set; }
        DateTime? EndDate { get; set; }
        decimal BaseSalary { get; set; }
        decimal InsuranceSalary { get; set; }
        string ContractStatus { get; set; }
        DateTime? SignedDate { get; set; }
        int RenewalAlertDays { get; set; }
        string? Note { get; set; }
    }
}
