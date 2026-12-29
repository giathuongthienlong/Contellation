// Thêm mới: Interface BLL kỳ công (mở/khóa/đóng và kiểm tra khóa trước khi ghi chấm công/đơn từ) (A3).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_AttendancePeriodService : In_TenantCrudService<In_AttendancePeriod, string>
    {
        Task LockPeriodAsync(HrmJwtPrincipal principal, string periodId, string? note = null, CancellationToken ct = default);
        Task UnlockPeriodAsync(HrmJwtPrincipal principal, string periodId, CancellationToken ct = default);
        Task ClosePeriodAsync(HrmJwtPrincipal principal, string periodId, string? note = null, CancellationToken ct = default);
        Task EnsurePeriodUnlockedAsync(HrmJwtPrincipal principal, DateTime workDate, CancellationToken ct = default);
    }
}
