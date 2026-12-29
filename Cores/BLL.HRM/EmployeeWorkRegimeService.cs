// Thêm mới: Service gán chế độ công cho nhân sự (A4).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeWorkRegimeService : TenantCrudServiceBase<In_EmployeeWorkRegime, int>, In_EmployeeWorkRegimeService
    {
        protected override string CacheScope => "hrm:employee-work-regimes";
        public EmployeeWorkRegimeService(In_EmployeeWorkRegimeRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
