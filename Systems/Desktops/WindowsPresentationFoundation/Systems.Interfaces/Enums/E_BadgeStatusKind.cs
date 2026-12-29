// Thêm mới: Phân loại màu trạng thái cho StatusChip trên Dashboard 01.2 theo bảng màu chuẩn Contellation.Custom.
namespace Systems.Interfaces.Enums
{
    /// <summary>
    /// Nhóm màu ngữ nghĩa của nhãn trạng thái (StatusChip).
    /// </summary>
    public enum E_BadgeStatusKind
    {
        /// <summary>Trạng thái trung tính.</summary>
        Neutral = 0,

        /// <summary>Trạng thái thông tin (đang tính, kiểm thử).</summary>
        Info = 1,

        /// <summary>Trạng thái thành công (đã duyệt, đã khóa công).</summary>
        Success = 2,

        /// <summary>Trạng thái cảnh báo (chờ duyệt, sắp hết hạn).</summary>
        Warning = 3,

        /// <summary>Trạng thái lỗi / từ chối / vi phạm.</summary>
        Error = 4
    }
}
