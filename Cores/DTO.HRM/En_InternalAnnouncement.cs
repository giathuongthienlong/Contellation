// Thêm mới: Thực thể thông báo nội bộ ánh xạ bảng [InternalAnnouncement].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("InternalAnnouncement", Schema = "dbo")]
    public sealed class En_InternalAnnouncement : En_TenantEntity<int>, In_InternalAnnouncement
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        [StringLength(20)]
        public string Priority { get; set; } = "Normal";

        [StringLength(50)]
        public string? PublishedBy { get; set; }

        public DateTime PublishedAt { get; set; } = DateTime.Now;
        public DateTime? ExpiresAt { get; set; }
        public bool IsPinned { get; set; }
    }
}
