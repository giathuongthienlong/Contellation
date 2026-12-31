// Thêm mới: DTO kết quả đọc thông tin mạng Wi-Fi hiện tại từ thiết bị di động (tách riêng 1 lớp/file theo chuẩn Contellation).
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Kết quả đọc thông tin mạng Wi-Fi đang kết nối trên thiết bị di động.
    /// </summary>
    public sealed class En_WifiConnectionInfo
    {
        public bool IsWifiConnected { get; set; }
        public string? Ssid { get; set; }
        public string? Bssid { get; set; }
        public string? DiagnosticMessage { get; set; }
    }
}
