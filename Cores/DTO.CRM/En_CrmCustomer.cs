// Thêm mới: Thực thể khách hàng CRM mẫu kế thừa En_TenantEntity (hỗ trợ đa công ty và bộ tự sinh truy vấn SQL).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.CRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.CRM
{
    [SqlTable("CrmCustomer", Schema = "dbo")]
    public sealed class En_CrmCustomer : En_TenantEntity<string>, In_CrmCustomer
    {
        [Required]
        [StringLength(50)]
        public string CustomerCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(30)]
        public string? Phone { get; set; }

        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(30)]
        public string Status { get; set; } = "Active";
    }
}
