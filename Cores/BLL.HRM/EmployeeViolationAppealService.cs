// Thêm mới: Service khiếu nại vi phạm với quy trình nộp -> xem xét -> giải quyết và tự điều chỉnh phạt/KPI khi duyệt (A1).
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeViolationAppealService : TenantCrudServiceBase<In_EmployeeViolationAppeal, int>, In_EmployeeViolationAppealService
    {
        private readonly In_EmployeeViolationRepository _violationRepo;
        protected override string CacheScope => "hrm:violation-appeals";

        public EmployeeViolationAppealService(
            In_EmployeeViolationAppealRepository repo,
            In_EmployeeViolationRepository violationRepo,
            In_CacheService cache) : base(repo, cache)
        {
            _violationRepo = violationRepo;
        }

        public async Task<int> SubmitAppealAsync(HrmJwtPrincipal principal, In_EmployeeViolationAppeal appeal, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(appeal);
            var scope = ResolveAllowedCompanies(principal);
            In_EmployeeViolation? violation = await _violationRepo.GetByIdAsync(appeal.ViolationId, scope, ct: ct).ConfigureAwait(false);
            if (violation is null)
                throw new HrmBusinessException("Không tìm thấy bản ghi vi phạm trong phạm vi công ty.", 404, "VIOLATION_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ nộp khiếu nại cho bản ghi vi phạm của công ty con (403).
            HrmTenantGuard.EnsureWritable(violation.CompanyId, "Không tìm thấy bản ghi vi phạm trong phạm vi công ty.", "VIOLATION_NOT_FOUND");

            appeal.Status = "Submitted";
            appeal.CompanyId = principal.ActiveCompanyId;
            appeal.CreateTime = DateTime.Now;
            appeal.IsDeleted = false;
            int id = await _repo.InsertAndGetIdentityAsync(appeal, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return id;
        }

        public async Task StartReviewAsync(HrmJwtPrincipal principal, int appealId, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_EmployeeViolationAppeal? appeal = await _repo.GetByIdAsync(appealId, scope, ct: ct).ConfigureAwait(false);
            if (appeal is null)
                throw new HrmBusinessException("Không tìm thấy đơn khiếu nại.", 404, "APPEAL_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ chuyển trạng thái khiếu nại của công ty con (403).
            HrmTenantGuard.EnsureWritable(appeal.CompanyId, "Không tìm thấy đơn khiếu nại.", "APPEAL_NOT_FOUND");
            if (!string.Equals(appeal.Status, "Submitted", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Chỉ được chuyển sang xem xét khi đơn đang ở trạng thái Submitted.", 409, "INVALID_APPEAL_STATE");

            appeal.Status = "UnderReview";
            appeal.ReviewedBy = principal.EmployeeId ?? principal.Username;
            appeal.UpdateBy = appeal.ReviewedBy;
            appeal.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(appeal, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }

        public async Task ResolveAppealAsync(HrmJwtPrincipal principal, int appealId, In_ResolveAppealRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            var scope = ResolveAllowedCompanies(principal);
            In_EmployeeViolationAppeal? appeal = await _repo.GetByIdAsync(appealId, scope, ct: ct).ConfigureAwait(false);
            if (appeal is null)
                throw new HrmBusinessException("Không tìm thấy đơn khiếu nại.", 404, "APPEAL_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ giải quyết khiếu nại của công ty con (403).
            HrmTenantGuard.EnsureWritable(appeal.CompanyId, "Không tìm thấy đơn khiếu nại.", "APPEAL_NOT_FOUND");
            if (string.Equals(appeal.Status, "Approved", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(appeal.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Đơn khiếu nại đã được giải quyết trước đó.", 409, "APPEAL_ALREADY_RESOLVED");

            appeal.Status = request.Approve ? "Approved" : "Rejected";
            appeal.ReviewedBy = principal.EmployeeId ?? principal.Username;
            appeal.ReviewedAt = DateTime.Now;
            appeal.ResolutionNote = request.ResolutionNote;
            appeal.AdjustedPenaltyAmount = request.AdjustedPenaltyAmount;
            appeal.AdjustedKpiPoints = request.AdjustedKpiPoints;
            appeal.UpdateBy = appeal.ReviewedBy;
            appeal.UpdateTime = DateTime.Now;

            await _repo.UpdateAsync(appeal, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);

            // Nếu chấp nhận khiếu nại và có mức điều chỉnh tiền phạt/điểm KPI thì đồng bộ ngược lại bản ghi vi phạm gốc.
            if (request.Approve && (request.AdjustedPenaltyAmount.HasValue || request.AdjustedKpiPoints.HasValue))
            {
                In_EmployeeViolation? violation = await _violationRepo.GetByIdAsync(appeal.ViolationId, scope, ct: ct).ConfigureAwait(false);
                if (violation is not null)
                {
                    if (request.AdjustedPenaltyAmount.HasValue) violation.PenaltyAmount = request.AdjustedPenaltyAmount.Value;
                    if (request.AdjustedKpiPoints.HasValue) violation.KpiPenaltyPoints = request.AdjustedKpiPoints.Value;
                    violation.UpdateBy = appeal.ReviewedBy;
                    violation.UpdateTime = DateTime.Now;
                    await _violationRepo.UpdateAsync(violation, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
                    _cache.RemoveByPrefix("hrm:violations");
                }
            }

            _cache.RemoveByPrefix(CacheScope);
        }
    }
}
