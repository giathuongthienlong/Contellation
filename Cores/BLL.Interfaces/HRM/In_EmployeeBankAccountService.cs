// Thêm mới: Interface BLL tài khoản ngân hàng nhân sự (A6).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeBankAccountService : In_TenantCrudService<In_EmployeeBankAccount, int> { }
}
