// Thêm mới: Interface BLL đơn từ chấm công hợp nhất mở rộng (A2).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_AttendanceRequestService : In_TenantCrudService<In_AttendanceRequest, long>
    {
        Task<long> SubmitRequestAsync(HrmJwtPrincipal principal, In_AttendanceRequest request, CancellationToken ct = default);
        Task ApproveRequestAsync(HrmJwtPrincipal principal, long requestId, bool approve, string? note = null, CancellationToken ct = default);
    }
}
