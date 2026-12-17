namespace Contellation.Custom.Enums
{
    // Thêm mới (yêu cầu "Loadings hiển thị phần trăm theo số lượng hoặc dung lượng"):
    // cho biết Value/Maximum của ui:Loading / ui:LoadingScreen đang đo bằng đơn vị gì để định dạng chữ tiến độ cho đúng.
    /// <summary>Đơn vị của <c>Value</c>/<c>Maximum</c> khi Loading ở chế độ có tiến độ (IsIndeterminate = false).</summary>
    public enum LoadingProgressUnit
    {
        /// <summary>Chỉ hiện phần trăm, ví dụ "42%".</summary>
        Percent,

        /// <summary>Theo số lượng (đã xử lý / tổng), ví dụ "42 / 100 (42%)".</summary>
        Count,

        /// <summary>Theo dung lượng tính bằng byte, tự đổi B/KB/MB/GB/TB, ví dụ "12.3 MB / 50 MB (24%)".</summary>
        Bytes
    }
}
