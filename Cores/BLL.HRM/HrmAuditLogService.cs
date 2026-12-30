// Thêm mới: Service ghi và tra cứu Audit Log tự động gắn CompanyId và ActorUserId từ JWT Principal.
using BLL.Interfaces.HRM;
using DAL.Interfaces.HRM;
using Contellation.General.Interfaces.Server;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class HrmAuditLogService : In_HrmAuditLogService
    {
        private readonly In_HrmAuditLogRepository _repo;

        public HrmAuditLogService(In_HrmAuditLogRepository repo)
        {
            _repo = repo;
        }

        public Task<List<In_HrmAuditLog>> GetRecentAsync(HrmJwtPrincipal principal, string? tableName = null, int pageIndex = 1, int pageSize = 50, CancellationToken ct = default)
        {
            // Sửa: Nhật ký chỉ đọc theo phạm vi công ty của request (mặc định công ty đang làm việc), không còn theo toàn bộ cmps.
            SqlTenantScope? tenantScope = SqlTenantScopeAccessor.Current;
            IReadOnlyCollection<string> scope = tenantScope is not null
                ? tenantScope.ReadCompanyIds
                : (string.IsNullOrWhiteSpace(principal.ActiveCompanyId) ? Array.Empty<string>() : new[] { principal.ActiveCompanyId });
            return _repo.GetRecentAsync(scope, tableName, pageIndex, pageSize, ct);
        }

        public Task WriteAsync(HrmJwtPrincipal principal, string tableName, string recordId, string action, string? oldValuesJson = null, string? newValuesJson = null, CancellationToken ct = default)
        {
            return _repo.WriteAsync(new En_HrmAuditLog
            {
                CompanyId = principal.ActiveCompanyId,
                TableName = tableName,
                RecordId = recordId,
                Action = action,
                ActorUserId = principal.UserId,
                OldValuesJson = oldValuesJson,
                NewValuesJson = newValuesJson,
                CreateTime = DateTime.Now
            }, ct);
        }
    }
}
