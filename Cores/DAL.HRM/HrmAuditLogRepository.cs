// Thêm mới: Repository ghi và tra cứu Audit Log bằng bộ tự sinh truy vấn SQL.
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class HrmAuditLogRepository : In_HrmAuditLogRepository
    {
        private readonly In_HrmDbContext _db;

        public HrmAuditLogRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_HrmAuditLog>> GetRecentAsync(
            IReadOnlyCollection<string> allowedCompanyIds,
            string? tableName = null,
            int pageIndex = 1,
            int pageSize = 50,
            CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter
            {
                AllowedCompanyIds = allowedCompanyIds,
                OrderBy = nameof(En_HrmAuditLog.CreateTime),
                OrderDescending = true,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
            if (!string.IsNullOrWhiteSpace(tableName))
                filter.Equals[nameof(En_HrmAuditLog.TableName)] = tableName.Trim();

            return _db.HrmDb.SelectAsync<In_HrmAuditLog, En_HrmAuditLog>(filter, ct);
        }

        public async Task WriteAsync(In_HrmAuditLog log, CancellationToken ct = default)
        {
            En_HrmAuditLog entity = log is En_HrmAuditLog e ? e : ObjectMapper.MapObjectToClass<En_HrmAuditLog>(log);
            await _db.HrmDb.InsertAsync(entity, ct).ConfigureAwait(false);
        }
    }
}
