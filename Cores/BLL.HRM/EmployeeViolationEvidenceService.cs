// Thêm mới: Service bằng chứng vi phạm (A1).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeViolationEvidenceService : TenantCrudServiceBase<In_EmployeeViolationEvidence, int>, In_EmployeeViolationEvidenceService
    {
        protected override string CacheScope => "hrm:violation-evidence";
        public EmployeeViolationEvidenceService(In_EmployeeViolationEvidenceRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
