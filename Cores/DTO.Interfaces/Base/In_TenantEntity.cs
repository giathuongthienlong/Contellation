// Thêm mới: Interface kế thừa In_AuditableEntity bổ sung CompanyId phục vụ phân tách dữ liệu đa công ty (Multi-Company).
namespace DTO.Interfaces.Base
{
    public interface In_TenantEntity<TKey> : In_AuditableEntity<TKey>
    {
        string CompanyId { get; set; }
    }
}
