// Thêm mới: Giao diện nhóm menu (Section) trên thanh bên trái của Main Shell 01.2.
namespace Systems.Interfaces
{
    /// <summary>
    /// Nhóm menu trên thanh điều hướng bên trái (TỔNG QUAN, NHÂN SỰ, CHẤM CÔNG & CA...).
    /// </summary>
    public interface In_SidebarSection
    {
        /// <summary>Tiêu đề nhóm viết hoa.</summary>
        string Title { get; set; }

        /// <summary>Danh sách mục điều hướng thuộc nhóm.</summary>
        IReadOnlyList<In_SidebarNavItem> Items { get; set; }
    }
}
