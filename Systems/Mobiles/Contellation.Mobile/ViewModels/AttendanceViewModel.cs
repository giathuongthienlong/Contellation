// Thêm mới: ViewModel màn hình Chấm công Mobile (QR động từ Desktop, Wi-Fi nội bộ, và quét QR đăng nhập Desktop).
using Contellation.Mobile.Services;
using DTO.HRM;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Điều phối chấm công qua QR Desktop, chấm công 1 chạm qua Wi-Fi nội bộ, và quét QR đăng nhập Desktop.
    /// </summary>
    public sealed class AttendanceViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly In_WifiInfoService _wifiService;
        private readonly In_QrScannerService _qrScanner;
        private readonly MobileSessionStore _session;

        private string _wifiSsid = string.Empty;
        private string _wifiBssid = string.Empty;
        private string _wifiStatusText = "Chưa kiểm tra Wi-Fi";
        private string _todaySummaryText = "Đang tải trạng thái chấm công hôm nay...";

        public AttendanceViewModel(
            MobileHrmApiClient api,
            In_WifiInfoService wifiService,
            In_QrScannerService qrScanner,
            MobileSessionStore session)
        {
            _api = api;
            _wifiService = wifiService;
            _qrScanner = qrScanner;
            _session = session;

            RefreshCommand = new Command(async () => await LoadAsync());
            ScanAttendanceQrCommand = new Command(async () => await CheckInByQrAsync());
            WifiCheckInCommand = new Command(async () => await CheckInByWifiAsync("CheckIn"));
            WifiCheckOutCommand = new Command(async () => await CheckInByWifiAsync("CheckOut"));
            ScanDesktopLoginQrCommand = new Command(async () => await ApproveDesktopLoginQrAsync());
        }

        public string ActiveCompanyLabel => $"Công ty: {_session.ActiveCompanyId} • Tài khoản: {_session.Username}";

        public string WifiSsid
        {
            get => _wifiSsid;
            set => SetProperty(ref _wifiSsid, value);
        }

        public string WifiBssid
        {
            get => _wifiBssid;
            set => SetProperty(ref _wifiBssid, value);
        }

        public string WifiStatusText
        {
            get => _wifiStatusText;
            private set => SetProperty(ref _wifiStatusText, value);
        }

        public string TodaySummaryText
        {
            get => _todaySummaryText;
            private set => SetProperty(ref _todaySummaryText, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand ScanAttendanceQrCommand { get; }
        public ICommand WifiCheckInCommand { get; }
        public ICommand WifiCheckOutCommand { get; }
        public ICommand ScanDesktopLoginQrCommand { get; }

        public async Task LoadAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                OnPropertyChanged(nameof(ActiveCompanyLabel));

                En_WifiConnectionInfo wifi = await _wifiService.GetCurrentWifiAsync();
                if (!string.IsNullOrWhiteSpace(wifi.Ssid))
                {
                    WifiSsid = wifi.Ssid;
                }

                if (!string.IsNullOrWhiteSpace(wifi.Bssid))
                {
                    WifiBssid = wifi.Bssid;
                }

                WifiStatusText = wifi.IsWifiConnected
                    ? $"Đang kết nối Wi-Fi: {(string.IsNullOrWhiteSpace(wifi.Ssid) ? "(ẩn SSID)" : wifi.Ssid)}"
                    : (wifi.DiagnosticMessage ?? "Không phát hiện kết nối Wi-Fi.");

                En_MobileAttendanceSummary summary = await _api.GetMySummaryAsync();
                string inStr = summary.TodayCheckInTime.HasValue ? summary.TodayCheckInTime.Value.ToString("HH:mm") : "--:--";
                string outStr = summary.TodayCheckOutTime.HasValue ? summary.TodayCheckOutTime.Value.ToString("HH:mm") : "--:--";
                TodaySummaryText = $"Hôm nay: {summary.TodayStatus} | Vào: {inStr} • Ra: {outStr}";
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được trạng thái: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CheckInByQrAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                string? qrText = await _qrScanner.ScanAsync(
                    "Quét QR chấm công trên Desktop",
                    "Quét mã QR hiển thị ở màn hình 03.5 Kiosk & QR chấm công hoặc dán chuỗi QR:");

                if (string.IsNullOrWhiteSpace(qrText))
                {
                    return;
                }

                IsBusy = true;
                En_MobileCheckInRequest request = new()
                {
                    Mode = "QR",
                    Action = "Auto",
                    QrToken = qrText,
                    Note = $"Mobile QR ({DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model})"
                };

                string message = await _api.CheckInAsync(request);
                SetStatus(message, isError: false);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                SetStatus($"Chấm công QR thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CheckInByWifiAsync(string action)
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                En_WifiConnectionInfo wifi = await _wifiService.GetCurrentWifiAsync();
                string? ssid = !string.IsNullOrWhiteSpace(WifiSsid) ? WifiSsid : wifi.Ssid;
                string? bssid = !string.IsNullOrWhiteSpace(WifiBssid) ? WifiBssid : wifi.Bssid;

                En_MobileCheckInRequest request = new()
                {
                    Mode = "Wifi",
                    Action = action,
                    WifiSsid = ssid,
                    WifiBssid = bssid,
                    Note = $"Mobile Wi-Fi ({DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model})"
                };

                string message = await _api.CheckInAsync(request);
                SetStatus(message, isError: false);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                SetStatus($"Chấm công Wi-Fi bị từ chối: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ApproveDesktopLoginQrAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                string? qrText = await _qrScanner.ScanAsync(
                    "Quét QR đăng nhập Desktop",
                    "Quét mã QR ở màn hình đăng nhập Desktop WPF (chế độ Quét QR Mobile):");

                if (string.IsNullOrWhiteSpace(qrText))
                {
                    return;
                }

                IsBusy = true;
                string message = await _api.ApproveDesktopQrLoginAsync(qrText);
                SetStatus(message, isError: false);
            }
            catch (Exception ex)
            {
                SetStatus($"Phê duyệt đăng nhập QR thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
