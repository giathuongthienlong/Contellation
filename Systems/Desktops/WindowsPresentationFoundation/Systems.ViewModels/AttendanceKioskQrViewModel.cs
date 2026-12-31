// Thêm mới: ViewModel màn hình 03.5 hiển thị mã QR chấm công xoay vòng mỗi 30 giây và chế độ Kiosk chấm công trực tiếp trên Desktop.
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    public sealed class AttendanceKioskQrViewModel : OnChanged, In_AttendanceKioskQrViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_ToastService? _toast;
        private readonly DispatcherTimer _timer;

        private bool _isLoading;
        private ImageSource? _checkInQrImage;
        private string _checkInQrCodeText = string.Empty;
        private int _countdownSeconds = 30;
        private string _qrStatusText = "Nhấn 'Đổi mã ngay' hoặc chờ hệ thống tự xoay mã QR mỗi 30 giây.";
        private bool _autoRotateEnabled = true;

        private string _kioskUsername = string.Empty;
        private string _kioskPassword = string.Empty;
        private string _kioskNote = string.Empty;
        private string _lastPunchResult = "Chưa có lượt chấm công nào trong phiên này.";

        public AttendanceKioskQrViewModel(In_HrmApiClient apiClient, In_ToastService? toast = null)
        {
            _apiClient = apiClient;
            _toast = toast;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += async (_, _) =>
            {
                if (!AutoRotateEnabled) return;
                if (CountdownSeconds > 1)
                {
                    CountdownSeconds--;
                }
                else
                {
                    await IssueNewQrAsync();
                }
            };

            RotateQrNowCommand = new RelayCommand<object>(_ => _ = IssueNewQrAsync());
            SelfCheckInCommand = new RelayCommand<object>(_ => _ = SelfPunchAsync("CheckIn"));
            SelfCheckOutCommand = new RelayCommand<object>(_ => _ = SelfPunchAsync("CheckOut"));
            KioskCheckInCommand = new RelayCommand<object>(_ => _ = KioskPunchAsync("CheckIn"));
            KioskCheckOutCommand = new RelayCommand<object>(_ => _ = KioskPunchAsync("CheckOut"));
        }

        public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }
        public ImageSource? CheckInQrImage { get => _checkInQrImage; private set { _checkInQrImage = value; OnPropertyChanged(); } }
        public string CheckInQrCodeText { get => _checkInQrCodeText; private set { _checkInQrCodeText = value; OnPropertyChanged(); } }
        public int CountdownSeconds { get => _countdownSeconds; private set { _countdownSeconds = value; OnPropertyChanged(); } }
        public string QrStatusText { get => _qrStatusText; private set { _qrStatusText = value; OnPropertyChanged(); } }
        public bool AutoRotateEnabled { get => _autoRotateEnabled; set { _autoRotateEnabled = value; OnPropertyChanged(); } }

        public string KioskUsername { get => _kioskUsername; set { _kioskUsername = value; OnPropertyChanged(); } }
        public string KioskPassword { get => _kioskPassword; set { _kioskPassword = value; OnPropertyChanged(); } }
        public string KioskNote { get => _kioskNote; set { _kioskNote = value; OnPropertyChanged(); } }
        public string LastPunchResult { get => _lastPunchResult; private set { _lastPunchResult = value; OnPropertyChanged(); } }

        public ICommand RotateQrNowCommand { get; }
        public ICommand SelfCheckInCommand { get; }
        public ICommand SelfCheckOutCommand { get; }
        public ICommand KioskCheckInCommand { get; }
        public ICommand KioskCheckOutCommand { get; }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            await IssueNewQrAsync(ct);
            if (!_timer.IsEnabled) _timer.Start();
        }

        public void StopTimer()
        {
            if (_timer.IsEnabled) _timer.Stop();
        }

        private async Task IssueNewQrAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            try
            {
                var (token, qrPayload, qrPngBase64, rotateSeconds) = await _apiClient.IssueCheckInQrAsync(ct);
                CheckInQrCodeText = qrPayload;
                CheckInQrImage = DecodePngBase64(qrPngBase64);
                CountdownSeconds = rotateSeconds > 0 ? rotateSeconds : 30;
                QrStatusText = $"Mã QR hiệu lực 45s (tự xoay sau {CountdownSeconds}s) — Mã phiên: {token.Substring(0, Math.Min(12, token.Length))}...";
            }
            catch (Exception ex)
            {
                QrStatusText = $"Không thể tạo mã QR chấm công: {ex.Message}";
                _toast?.Error("Lỗi tạo mã QR chấm công", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SelfPunchAsync(string action)
        {
            IsLoading = true;
            try
            {
                string msg = await _apiClient.MobileCheckInAsync(new En_MobileCheckInRequest
                {
                    Mode = "Kiosk",
                    Action = action,
                    Note = string.IsNullOrWhiteSpace(KioskNote) ? "Chấm công trực tiếp trên phần mềm Desktop" : KioskNote.Trim()
                });
                LastPunchResult = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                _toast?.Success("Chấm công thành công", msg);
            }
            catch (Exception ex)
            {
                LastPunchResult = $"[{DateTime.Now:HH:mm:ss}] Lỗi: {ex.Message}";
                _toast?.Error("Chấm công thất bại", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task KioskPunchAsync(string action)
        {
            if (string.IsNullOrWhiteSpace(KioskUsername) || string.IsNullOrWhiteSpace(KioskPassword))
            {
                _toast?.Warning("Thiếu thông tin", "Vui lòng nhập tên đăng nhập và mật khẩu của nhân viên cần chấm công.");
                return;
            }
            IsLoading = true;
            try
            {
                string msg = await _apiClient.KioskLoginPunchAsync(new En_KioskPunchRequest
                {
                    UsernameOrEmail = KioskUsername.Trim(),
                    Password = KioskPassword,
                    Action = action,
                    Note = string.IsNullOrWhiteSpace(KioskNote) ? "Chấm công Kiosk Desktop" : KioskNote.Trim()
                });
                LastPunchResult = $"[{DateTime.Now:HH:mm:ss}] {KioskUsername.Trim()}: {msg}";
                KioskPassword = string.Empty;
                _toast?.Success("Chấm công Kiosk thành công", msg);
            }
            catch (Exception ex)
            {
                LastPunchResult = $"[{DateTime.Now:HH:mm:ss}] Lỗi: {ex.Message}";
                _toast?.Error("Chấm công Kiosk thất bại", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private static ImageSource? DecodePngBase64(string? base64)
        {
            if (string.IsNullOrWhiteSpace(base64)) return null;
            byte[] bytes = Convert.FromBase64String(base64);
            using var ms = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
    }
}
