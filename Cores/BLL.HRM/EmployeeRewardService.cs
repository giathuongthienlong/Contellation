// Thêm mới: Service nghiệp vụ EmployeeReward kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeRewardService : TenantCrudServiceBase<In_EmployeeReward, int>, In_EmployeeRewardService
    {
        protected override string CacheScope => "hrm_employeereward";
        public EmployeeRewardService(In_EmployeeRewardRepository repo, In_CacheService cache) : base(repo, cache) { }
        public async Task<int> ApproveAsync(HrmJwtPrincipal principal, int id, bool approve, CancellationToken ct = default)
        {
            In_EmployeeReward? current = await _repo.GetByIdAsync(id, ResolveAllowedCompanies(principal), useView: false, ct).ConfigureAwait(false);
            if (current is null)
                throw new BLL.Exceptions.HrmBusinessException("Không tìm thấy phiếu hoặc ngoài phạm vi công ty được phép.", 404, "NOT_FOUND");
            current.ApprovalStatus = approve ? "Approved" : "Rejected";
            current.ApprovedBy = principal.EmployeeId ?? principal.Username;
            current.ApprovedAt = DateTime.Now;
            return await UpdateAsync(principal, current, ct).ConfigureAwait(false);
        }
    }
}
