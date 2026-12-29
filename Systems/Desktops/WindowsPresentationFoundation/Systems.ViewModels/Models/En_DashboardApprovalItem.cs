// Thêm mới: Thực thể mục phê duyệt nhanh (Vi phạm, Đơn từ, To-do Task) trên Dashboard 01.2.
using Systems.Interfaces;
using Systems.Interfaces.Enums;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Mục chờ phê duyệt hiển thị trong bảng Phê duyệt nhanh.
    /// </summary>
    public sealed class En_DashboardApprovalItem : In_DashboardApprovalItem
    {
        public string Category { get; set; } = string.Empty;
        public string EmployeeAndUnit { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string StatusText { get; set; } = string.Empty;
        public E_BadgeStatusKind StatusKind { get; set; } = E_BadgeStatusKind.Warning;
    }
}
