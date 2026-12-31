// Thêm mới: Dịch mã trạng thái công việc sang tiếng Việt để dùng chung cho bảng theo dõi công việc và trang tổng quan.
namespace Systems.ViewModels.Services
{
    /// <summary>Chuyển mã trạng thái công việc của API thành tên tiếng Việt hiển thị.</summary>
    public static class HrmTaskStatusText
    {
        /// <summary>Trả về tên tiếng Việt của trạng thái; mã gửi lên API vẫn giữ nguyên.</summary>
        public static string Get(string? status) => (status ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "ASSIGNED" or "TODO" => "Đã giao",
            "INPROGRESS" => "Đang thực hiện",
            "TESTING" or "PENDINGTEST" or "REVIEW" => "Đang kiểm thử",
            "COMPLETED" or "DONE" => "Hoàn thành",
            "BACKLOG" => "Chờ xử lý",
            "REJECTED" => "Bị từ chối",
            "CANCELLED" => "Đã hủy",
            _ => status ?? string.Empty
        };
    }
}
