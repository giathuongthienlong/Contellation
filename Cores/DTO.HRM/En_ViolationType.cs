// Thêm mới: Thực thể danh mục loại vi phạm ánh xạ bảng [HRM].[dbo].[ViolationType].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("ViolationType", Schema = "dbo")]
    public sealed class En_ViolationType : En_TenantEntity<string>, In_ViolationType
    {
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [Range(1, 5)]
        public int SeverityLevel { get; set; } = 1;

        [Range(0, double.MaxValue)]
        public decimal DefaultPenaltyAmount { get; set; }

        [Range(0, 100)]
        public decimal DefaultKpiPenaltyPoints { get; set; }
    }
}
