// Thêm mới: Interface tài khoản ngân hàng của nhân sự (A6).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeBankAccount : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string BankName { get; set; }
        string? BankCode { get; set; }
        string? BranchName { get; set; }
        string AccountNumber { get; set; }
        string AccountHolderName { get; set; }
        bool IsPrimary { get; set; }
        string? Note { get; set; }
    }
}
