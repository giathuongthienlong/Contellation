// Thêm mới: Giao diện đọc thông tin mạng Wi-Fi hiện tại (SSID/BSSID) từ API gốc của thiết bị để chấm công nội bộ.
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Giao diện lấy thông tin Wi-Fi hiện tại của thiết bị (Android WifiManager / iOS CaptiveNetwork).
    /// </summary>
    public interface In_WifiInfoService
    {
        /// <summary>Đọc SSID và BSSID của điểm phát Wi-Fi đang kết nối.</summary>
        Task<En_WifiConnectionInfo> GetCurrentWifiAsync(CancellationToken ct = default);
    }
}
