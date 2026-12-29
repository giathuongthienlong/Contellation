// Thêm mới: Repository khiếu nại vi phạm kế thừa TenantRepositoryBase (A1).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeViolationAppealRepository : TenantRepositoryBase<In_EmployeeViolationAppeal, En_EmployeeViolationAppeal, int>, In_EmployeeViolationAppealRepository
    {
        public EmployeeViolationAppealRepository(In_HrmDbContext db) : base(db) { }
    }
}
