// Thêm mới: Thực thể nhóm mục điều hướng (Section) trên thanh bên trái Main Shell 01.2.
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Nhóm menu trên thanh điều hướng bên trái.
    /// </summary>
    public sealed class En_SidebarSection : In_SidebarSection
    {
        public string Title { get; set; } = string.Empty;
        public IReadOnlyList<In_SidebarNavItem> Items { get; set; } = Array.Empty<In_SidebarNavItem>();
    }
}
