// Thêm mới: Interface thông báo nội bộ theo công ty.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_InternalAnnouncement : In_TenantEntity<int>
    {
        string Title { get; set; }
        string Content { get; set; }
        string Priority { get; set; }
        string? PublishedBy { get; set; }
        DateTime PublishedAt { get; set; }
        DateTime? ExpiresAt { get; set; }
        bool IsPinned { get; set; }
    }
}
