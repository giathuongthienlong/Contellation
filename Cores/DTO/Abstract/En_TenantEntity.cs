// Thêm mới: Lớp cơ sở đa công ty kế thừa En_AuditableEntity, gắn [SqlTenantColumn] để bộ sinh truy vấn tự lọc CompanyId.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Base;
using System.ComponentModel.DataAnnotations;

namespace DTO.Abstract
{
    public abstract class En_TenantEntity<TKey> : En_AuditableEntity<TKey>, In_TenantEntity<TKey>
    {
        [SqlTenantColumn]
        [StringLength(50)]
        public string CompanyId { get; set; } = "CMP_A";
    }
}
