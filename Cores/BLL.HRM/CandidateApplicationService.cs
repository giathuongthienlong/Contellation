// Thêm mới: Service nghiệp vụ CandidateApplication kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class CandidateApplicationService : TenantCrudServiceBase<In_CandidateApplication, int>, In_CandidateApplicationService
    {
        protected override string CacheScope => "hrm_candidateapplication";
        public CandidateApplicationService(In_CandidateApplicationRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
