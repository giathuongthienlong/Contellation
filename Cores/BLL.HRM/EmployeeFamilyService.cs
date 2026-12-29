// Thêm mới: Service quan hệ gia đình nhân sự (A6).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeFamilyService : TenantCrudServiceBase<In_EmployeeFamily, int>, In_EmployeeFamilyService
    {
        protected override string CacheScope => "hrm:employee-family";
        public EmployeeFamilyService(In_EmployeeFamilyRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
