// Thêm mới: Repository quan hệ gia đình nhân sự kế thừa TenantRepositoryBase (A6).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeFamilyRepository : TenantRepositoryBase<In_EmployeeFamily, En_EmployeeFamily, int>, In_EmployeeFamilyRepository
    {
        public EmployeeFamilyRepository(In_HrmDbContext db) : base(db) { }
    }
}
