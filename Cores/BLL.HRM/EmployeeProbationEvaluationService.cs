// Thêm mới: Service đánh giá thử việc nhân sự (tự động tính điểm tổng hợp và duyệt kết quả) (A6).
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
    public sealed class EmployeeProbationEvaluationService : TenantCrudServiceBase<In_EmployeeProbationEvaluation, int>, In_EmployeeProbationEvaluationService
    {
        protected override string CacheScope => "hrm:probation-evaluations";
        public EmployeeProbationEvaluationService(In_EmployeeProbationEvaluationRepository repo, In_CacheService cache) : base(repo, cache) { }

        public async Task ApproveEvaluationAsync(HrmJwtPrincipal principal, int evaluationId, string result, string? comments = null, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_EmployeeProbationEvaluation? eval = await _repo.GetByIdAsync(evaluationId, scope, ct: ct).ConfigureAwait(false);
            if (eval is null)
                throw new HrmBusinessException("Không tìm thấy phiếu đánh giá thử việc.", 404, "PROBATION_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ duyệt phiếu đánh giá thử việc của công ty con (403).
            HrmTenantGuard.EnsureWritable(eval.CompanyId, "Không tìm thấy phiếu đánh giá thử việc.", "PROBATION_NOT_FOUND");

            eval.OverallScore = eval.OverallScore > 0
                ? eval.OverallScore
                : Math.Round((eval.SkillScore + eval.AttitudeScore + eval.CultureFitScore) / 3m, 2);
            eval.Result = result;
            if (!string.IsNullOrWhiteSpace(comments)) eval.Comments = comments;
            eval.ApprovedBy = principal.EmployeeId ?? principal.Username;
            eval.ApprovedAt = DateTime.Now;
            eval.UpdateBy = eval.ApprovedBy;
            eval.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(eval, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }
    }
}
