// Thêm mới: Thực thể nhật ký kiểm toán thay đổi ánh xạ bảng [HrmAuditLog].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("HrmAuditLog", Schema = "dbo")]
    public sealed class En_HrmAuditLog : In_HrmAuditLog
    {
        [SqlKey]
        [SqlIdentity]
        public long Id { get; set; }

        [SqlTenantColumn]
        public string CompanyId { get; set; } = "CMP_A";

        public string TableName { get; set; } = string.Empty;
        public string RecordId { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public Guid? ActorUserId { get; set; }
        public string? OldValuesJson { get; set; }
        public string? NewValuesJson { get; set; }
        public DateTime CreateTime { get; set; } = DateTime.Now;
    }
}
