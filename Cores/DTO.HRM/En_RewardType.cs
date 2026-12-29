// Thêm mới: Thực thể danh mục khen thưởng ánh xạ bảng [RewardType].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("RewardType", Schema = "dbo")]
    public sealed class En_RewardType : En_TenantEntity<string>, In_RewardType
    {
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal DefaultBonusAmount { get; set; }

        [Range(0, 100)]
        public decimal DefaultKpiBonusPoints { get; set; }
    }
}
