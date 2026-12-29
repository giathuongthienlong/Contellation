// Thêm mới: Interface BLL đánh giá thử việc nhân sự (A6).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeProbationEvaluationService : In_TenantCrudService<In_EmployeeProbationEvaluation, int>
    {
        Task ApproveEvaluationAsync(HrmJwtPrincipal principal, int evaluationId, string result, string? comments = null, CancellationToken ct = default);
    }
}
