// Thêm mới: Interface DAL tài khoản ngân hàng nhân sự (A6).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeBankAccountRepository : In_TenantRepository<In_EmployeeBankAccount, int> { }
}
