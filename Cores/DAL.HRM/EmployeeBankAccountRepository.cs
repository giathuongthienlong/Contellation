// Thêm mới: Repository tài khoản ngân hàng nhân sự kế thừa TenantRepositoryBase (A6).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeBankAccountRepository : TenantRepositoryBase<In_EmployeeBankAccount, En_EmployeeBankAccount, int>, In_EmployeeBankAccountRepository
    {
        public EmployeeBankAccountRepository(In_HrmDbContext db) : base(db) { }
    }
}
