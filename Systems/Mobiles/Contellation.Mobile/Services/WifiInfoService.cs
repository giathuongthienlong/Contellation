// Thêm mới: Triển khai đọc SSID/BSSID Wi-Fi bằng API gốc của Android/iOS, không dùng thư viện ngoài.
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Triển khai <see cref="In_WifiInfoService"/> dùng API nền tảng gốc để xác thực Wi-Fi nội bộ công ty.
    /// </summary>
    public sealed class WifiInfoService : In_WifiInfoService
    {
        public async Task<En_WifiConnectionInfo> GetCurrentWifiAsync(CancellationToken ct = default)
        {
#if ANDROID
            try
            {
                PermissionStatus locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (locationStatus != PermissionStatus.Granted)
                {
                    locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                }

                Android.Content.Context context = Android.App.Application.Context;
                Android.Net.ConnectivityManager? connectivity =
                    context.GetSystemService(Android.Content.Context.ConnectivityService) as Android.Net.ConnectivityManager;

                bool isWifi = false;
                if (connectivity?.ActiveNetwork is Android.Net.Network activeNet)
                {
                    Android.Net.NetworkCapabilities? caps = connectivity.GetNetworkCapabilities(activeNet);
                    isWifi = caps?.HasTransport(Android.Net.TransportType.Wifi) == true;
                }

                Android.Net.Wifi.WifiManager? wifiManager =
                    context.GetSystemService(Android.Content.Context.WifiService) as Android.Net.Wifi.WifiManager;
#pragma warning disable CA1422 // Dùng ConnectionInfo để tương thích Android API 24+ cho đến khi chuyển sang NetworkCallback.
                Android.Net.Wifi.WifiInfo? info = wifiManager?.ConnectionInfo;
#pragma warning restore CA1422

                string? rawSsid = info?.SSID?.Trim('"');
                if (string.Equals(rawSsid, "<unknown ssid>", StringComparison.OrdinalIgnoreCase))
                {
                    rawSsid = null;
                }

                string? rawBssid = info?.BSSID;
                if (string.Equals(rawBssid, "02:00:00:00:00:00", StringComparison.OrdinalIgnoreCase))
                {
                    rawBssid = null;
                }

                return new En_WifiConnectionInfo
                {
                    IsWifiConnected = isWifi || !string.IsNullOrWhiteSpace(rawSsid),
                    Ssid = rawSsid,
                    Bssid = rawBssid,
                    DiagnosticMessage = locationStatus == PermissionStatus.Granted
                        ? (string.IsNullOrWhiteSpace(rawSsid) ? "Đang bật Wi-Fi nhưng Android chưa trả SSID (có thể cần bật GPS)." : null)
                        : "Chưa cấp quyền vị trí nên Android ẩn tên Wi-Fi (SSID); hệ thống vẫn gửi IP để kiểm tra."
                };
            }
            catch (Exception ex)
            {
                return new En_WifiConnectionInfo
                {
                    IsWifiConnected = false,
                    DiagnosticMessage = $"Không đọc được thông tin Wi-Fi: {ex.Message}"
                };
            }
#else
            await Task.CompletedTask;
            return new En_WifiConnectionInfo
            {
                IsWifiConnected = false,
                DiagnosticMessage = "Nền tảng hiện tại cần nhập tay SSID/BSSID hoặc dựa vào IP mạng nội bộ."
            };
#endif
        }
    }
}
