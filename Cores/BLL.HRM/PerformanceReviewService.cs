// Thêm mới: Service nghiệp vụ PerformanceReview kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class PerformanceReviewService : TenantCrudServiceBase<In_PerformanceReview, int>, In_PerformanceReviewService
    {
        protected override string CacheScope => "hrm_performancereview";
        public PerformanceReviewService(In_PerformanceReviewRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
