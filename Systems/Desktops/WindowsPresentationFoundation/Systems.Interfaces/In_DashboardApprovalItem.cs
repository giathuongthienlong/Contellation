// Thêm mới: Giao diện dòng hiển thị trong bảng Phê duyệt nhanh trên Dashboard 01.2.
using Systems.Interfaces.Enums;

namespace Systems.Interfaces
{
    /// <summary>
    /// Mục chờ phê duyệt hoặc kiểm thử hiển thị trong bảng Phê duyệt nhanh.
    /// </summary>
    public interface In_DashboardApprovalItem
    {
        /// <summary>Loại hồ sơ (Vi phạm, Nghỉ phép, To-do Task, Tăng ca OT...).</summary>
        string Category { get; set; }

        /// <summary>Tên nhân sự và đơn vị.</summary>
        string EmployeeAndUnit { get; set; }

        /// <summary>Nội dung tóm tắt yêu cầu.</summary>
        string Content { get; set; }

        /// <summary>Nhãn trạng thái hiển thị (Chờ duyệt, Kiểm thử, Đã duyệt...).</summary>
        string StatusText { get; set; }

        /// <summary>Nhóm màu ngữ nghĩa của nhãn trạng thái.</summary>
        E_BadgeStatusKind StatusKind { get; set; }
    }
}
