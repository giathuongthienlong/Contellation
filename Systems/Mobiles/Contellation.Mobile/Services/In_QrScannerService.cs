// Thêm mới: Giao diện quét mã QR dùng chung cho chấm công QR và phê duyệt đăng nhập Desktop qua QR.
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Giao diện quét mã QR trên thiết bị di động (có thể gắn CameraX/AVFoundation hoặc nhập dự phòng trên giả lập).
    /// </summary>
    public interface In_QrScannerService
    {
        /// <summary>Mở bộ quét QR và trả về chuỗi nội dung mã QR, hoặc <c>null</c> nếu người dùng hủy.</summary>
        Task<string?> ScanAsync(string promptTitle, string promptMessage, CancellationToken ct = default);
    }
}
