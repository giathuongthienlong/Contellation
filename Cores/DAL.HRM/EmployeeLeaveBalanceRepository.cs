// Thêm mới: Repository số dư phép năm kế thừa TenantRepositoryBase (A5).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeLeaveBalanceRepository : TenantRepositoryBase<In_EmployeeLeaveBalance, En_EmployeeLeaveBalance, int>, In_EmployeeLeaveBalanceRepository
    {
        public EmployeeLeaveBalanceRepository(In_HrmDbContext db) : base(db) { }
    }
}
