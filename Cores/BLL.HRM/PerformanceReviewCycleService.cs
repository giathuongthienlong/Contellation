// Thêm mới: Service nghiệp vụ PerformanceReviewCycle kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class PerformanceReviewCycleService : TenantCrudServiceBase<In_PerformanceReviewCycle, string>, In_PerformanceReviewCycleService
    {
        protected override string CacheScope => "hrm_performancereviewcycle";
        public PerformanceReviewCycleService(In_PerformanceReviewCycleRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
