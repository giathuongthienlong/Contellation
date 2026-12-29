// Thêm mới: Thực thể khen thưởng nhân sự ánh xạ bảng [EmployeeReward].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeReward", Schema = "dbo", ViewName = "vw_EmployeeRewardDetail")]
    public sealed class En_EmployeeReward : En_TenantEntity<int>, In_EmployeeReward
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string IdRewardType { get; set; } = string.Empty;

        public DateTime RewardDate { get; set; } = DateTime.Today;

        [StringLength(500)]
        public string? Reason { get; set; }

        [Range(0, double.MaxValue)]
        public decimal BonusAmount { get; set; }

        [Range(0, 100)]
        public decimal KpiBonusPoints { get; set; }

        [StringLength(20)]
        public string ApprovalStatus { get; set; } = "Pending";

        [StringLength(50)]
        public string? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }
    }
}
