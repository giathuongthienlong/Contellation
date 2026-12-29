// Thêm mới: Thực thể tài sản công ty ánh xạ bảng [CompanyAsset].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("CompanyAsset", Schema = "dbo")]
    public sealed class En_CompanyAsset : En_TenantEntity<string>, In_CompanyAsset
    {
        [Required]
        [StringLength(50)]
        public string AssetCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(80)]
        public string? Category { get; set; }

        [StringLength(100)]
        public string? SerialNumber { get; set; }

        public DateTime? PurchaseDate { get; set; }

        [StringLength(20)]
        public string AssetStatus { get; set; } = "Available";
    }
}
