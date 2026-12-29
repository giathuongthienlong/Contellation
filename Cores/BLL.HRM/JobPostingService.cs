// Thêm mới: Service nghiệp vụ JobPosting kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class JobPostingService : TenantCrudServiceBase<In_JobPosting, string>, In_JobPostingService
    {
        protected override string CacheScope => "hrm_jobposting";
        public JobPostingService(In_JobPostingRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
