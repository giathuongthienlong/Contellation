// Thêm mới: Giao diện một mục điều hướng trên thanh bên trái của Main Shell 01.2.
namespace Systems.Interfaces
{
    /// <summary>
    /// Mục menu điều hướng trên thanh bên trái, dựng từ dữ liệu /api/hrm/menus/my.
    /// </summary>
    public interface In_SidebarNavItem
    {
        /// <summary>Mã định danh menu.</summary>
        string Id { get; set; }

        /// <summary>Mã code menu (ví dụ HRM_DASHBOARD).</summary>
        string MenuCode { get; set; }

        /// <summary>Tên hiển thị tiếng Việt.</summary>
        string DisplayName { get; set; }

        /// <summary>Đường dẫn định tuyến nội bộ.</summary>
        string? RoutePath { get; set; }

        /// <summary>Mã biểu tượng nếu có.</summary>
        string? IconKey { get; set; }

        // Thêm mới: Chuỗi tên biểu tượng Contellation.Icons (vd: fa:House, fa:Users) để hiển thị ở cả thanh menu mở rộng và thu gọn.
        /// <summary>Chuỗi định danh biểu tượng cho control Contellation.Icons.Wpf.Icon.</summary>
        string IconKind { get; set; }

        /// <summary>Trạng thái mục đang được chọn.</summary>
        bool IsSelected { get; set; }

        /// <summary>Quyền xem / tạo / sửa / xóa / duyệt từ ma trận phân quyền.</summary>
        bool CanView { get; set; }
        bool CanCreate { get; set; }
        bool CanUpdate { get; set; }
        bool CanDelete { get; set; }
        bool CanApprove { get; set; }
    }
}
