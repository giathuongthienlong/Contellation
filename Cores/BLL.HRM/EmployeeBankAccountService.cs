// Thêm mới: Service tài khoản ngân hàng nhân sự (A6).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeBankAccountService : TenantCrudServiceBase<In_EmployeeBankAccount, int>, In_EmployeeBankAccountService
    {
        protected override string CacheScope => "hrm:employee-bank-accounts";
        public EmployeeBankAccountService(In_EmployeeBankAccountRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
