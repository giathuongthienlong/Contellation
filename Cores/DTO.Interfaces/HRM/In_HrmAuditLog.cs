// Thêm mới: Interface nhật ký thay đổi dữ liệu (Audit Log) theo công ty.
namespace DTO.Interfaces.HRM
{
    public interface In_HrmAuditLog
    {
        long Id { get; set; }
        string CompanyId { get; set; }
        string TableName { get; set; }
        string RecordId { get; set; }
        string Action { get; set; }
        Guid? ActorUserId { get; set; }
        string? OldValuesJson { get; set; }
        string? NewValuesJson { get; set; }
        DateTime CreateTime { get; set; }
    }
}
