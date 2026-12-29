// Thêm mới: Interface BLL khiếu nại vi phạm (nộp -> xem xét -> giải quyết) (A1).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeViolationAppealService : In_TenantCrudService<In_EmployeeViolationAppeal, int>
    {
        Task<int> SubmitAppealAsync(HrmJwtPrincipal principal, In_EmployeeViolationAppeal appeal, CancellationToken ct = default);
        Task StartReviewAsync(HrmJwtPrincipal principal, int appealId, CancellationToken ct = default);
        Task ResolveAppealAsync(HrmJwtPrincipal principal, int appealId, In_ResolveAppealRequest request, CancellationToken ct = default);
    }
}
