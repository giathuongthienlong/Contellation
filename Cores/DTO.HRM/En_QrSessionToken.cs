// Thêm mới: Thực thể phiên QR đăng nhập Desktop và QR chấm công xoay vòng [QrSessionToken].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("QrSessionToken", Schema = "dbo")]
    public sealed class En_QrSessionToken : En_TenantEntity<string>, In_QrSessionToken
    {
        [SqlKey]
        [Required]
        [StringLength(64)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(DesktopLogin|CheckIn)$")]
        public string Purpose { get; set; } = "DesktopLogin";

        [Required]
        [RegularExpression("^(Pending|Approved|Consumed|Expired|Cancelled)$")]
        public string Status { get; set; } = "Pending";

        [StringLength(50)]
        public string? RequestedCompanyId { get; set; }

        [StringLength(50)]
        public string? ApprovedUserId { get; set; }

        [StringLength(12)]
        public string? ApprovedEmployeeId { get; set; }

        [StringLength(100)]
        public string? ApprovedUsername { get; set; }

        [StringLength(200)]
        public string? ClientInfo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime? ConsumedAt { get; set; }
    }
}
