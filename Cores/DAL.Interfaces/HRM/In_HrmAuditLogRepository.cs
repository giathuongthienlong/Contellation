// Thêm mới: Interface Repository nhật ký kiểm toán thay đổi (Audit Log) theo công ty.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_HrmAuditLogRepository
    {
        Task<List<In_HrmAuditLog>> GetRecentAsync(IReadOnlyCollection<string> allowedCompanyIds, string? tableName = null, int pageIndex = 1, int pageSize = 50, CancellationToken ct = default);
        Task WriteAsync(In_HrmAuditLog log, CancellationToken ct = default);
    }
}
