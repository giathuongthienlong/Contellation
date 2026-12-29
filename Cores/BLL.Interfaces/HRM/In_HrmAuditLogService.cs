// Thêm mới: Interface BLL tra cứu và ghi nhật ký thay đổi (Audit Log) theo phạm vi công ty.
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_HrmAuditLogService
    {
        Task<List<In_HrmAuditLog>> GetRecentAsync(HrmJwtPrincipal principal, string? tableName = null, int pageIndex = 1, int pageSize = 50, CancellationToken ct = default);
        Task WriteAsync(HrmJwtPrincipal principal, string tableName, string recordId, string action, string? oldValuesJson = null, string? newValuesJson = null, CancellationToken ct = default);
    }
}
