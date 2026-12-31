// Thêm mới: ViewModel màn hình 01.1 Đăng nhập (Multi-Company & Module), nối thẳng API POST /api/hrm/auth/login, me/companies, switch-company và me/modules.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Themes;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Themes;
using Contellation.General;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using System.Collections.ObjectModel;
using Systems.Interfaces;
using Systems.ViewModels.Models;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Systems.ViewModels.Services;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel cho màn hình 01.1 Login theo Figma, sử dụng ThemeManager và HrmApiClient thuần BCL.
    /// </summary>
    public sealed class LoginViewModel : OnChanged, In_LoginViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmApiConfig _config;
        // Thêm mới: Dịch vụ Toast để thay thế InfoBar lỗi trên màn hình Đăng nhập.
        private readonly In_ToastService _toast;
        private readonly RelayCommand<object> _loginCommand;

        private string _usernameOrEmail = string.Empty;
        private string _password = string.Empty;
        private bool _rememberMe = true;
        private bool _isLoading;
        private bool _hasError;
        private string _errorMessage = string.Empty;
        private In_CompanyOption? _selectedCompany;
        // Thêm mới: Trạng thái chuyển đổi giữa đăng nhập mật khẩu, quét QR từ Mobile (A3) và Kiosk chấm công nhanh (A2).
        private int _loginModeIndex;
        private ImageSource? _qrLoginImage;
        private string _qrLoginStatusText = "Quét mã QR bằng ứng dụng Contellation Mobile để đăng nhập.";
        private int _qrLoginCountdownSeconds;
        private string? _qrLoginToken;
        private string _kioskStatusText = "Nhập tài khoản và bấm Chấm công VÀO hoặc RA.";
        private DispatcherTimer? _qrCountdownTimer;
        private CancellationTokenSource? _qrPollCts;
        // Xóa: Bỏ trường lưu phân hệ được chọn vì màn hình đăng nhập không còn cho chọn phân hệ.

        public string UsernameOrEmail
        {
            get => _usernameOrEmail;
            set
            {
                if (SetProperty(ref _usernameOrEmail, value))
                {
                    ClearError();
                    _loginCommand.NotifyCanExecuteChanged();
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                {
                    ClearError();
                    _loginCommand.NotifyCanExecuteChanged();
                }
            }
        }

        public bool RememberMe
        {
            get => _rememberMe;
            set => SetProperty(ref _rememberMe, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    OnPropertyChanged(nameof(SubmitButtonText));
                    _loginCommand.NotifyCanExecuteChanged();
                }
            }
        }

        public bool HasError
        {
            get => _hasError;
            set => SetProperty(ref _hasError, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public string SubmitButtonText => IsLoading
            ? "Đang xác thực..."
            : "Đăng nhập"; // Sửa: Nút đăng nhập dùng chung cho toàn bộ nền tảng Contellation.

        public string ThemeToggleText => ThemeManager.CurrentTheme == ApplicationTheme.Dark
            ? "Giao diện: Tối 🌙"
            : "Giao diện: Sáng ☀";

        public string ApiBaseUrl => _config.BaseUrl;

        public ObservableCollection<In_CompanyOption> CompanyOptions { get; } = new();

        public In_CompanyOption? SelectedCompany
        {
            get => _selectedCompany;
            set => SetProperty(ref _selectedCompany, value);
        }

        // Xóa: Bỏ danh sách và thuộc tính chọn phân hệ truy cập; việc chọn phân hệ thực hiện trên menu chính.

        public IRelayCommand LoginCommand => _loginCommand;
        // Xóa: Bỏ lệnh chọn phân hệ cùng với nhóm nút tương ứng.
        public IRelayCommand ToggleThemeCommand { get; }
        public IRelayCommand ForgotPasswordCommand { get; }
        public bool IsPasswordLoginMode => _loginModeIndex == 0;
        public bool IsQrLoginMode => _loginModeIndex == 1;
        public bool IsKioskMode => _loginModeIndex == 2;
        public ImageSource? QrLoginImage { get => _qrLoginImage; private set { _qrLoginImage = value; OnPropertyChanged(); } }
        public string QrLoginStatusText { get => _qrLoginStatusText; private set { _qrLoginStatusText = value; OnPropertyChanged(); } }
        public int QrLoginCountdownSeconds { get => _qrLoginCountdownSeconds; private set { _qrLoginCountdownSeconds = value; OnPropertyChanged(); } }
        public string KioskStatusText { get => _kioskStatusText; private set { _kioskStatusText = value; OnPropertyChanged(); } }
        public IRelayCommand SwitchToPasswordModeCommand { get; }
        public IRelayCommand SwitchToQrModeCommand { get; }
        public IRelayCommand SwitchToKioskModeCommand { get; }
        public IRelayCommand RefreshQrLoginCommand { get; }
        public IRelayCommand KioskCheckInCommand { get; }
        public IRelayCommand KioskCheckOutCommand { get; }

        public event EventHandler? LoginSucceeded;

        public LoginViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmApiConfig config, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _config = config;
            _toast = toastService ?? ToastService.Default;

            _loginCommand = new RelayCommand<object>(_ => _ = ExecuteLoginAsync(), _ => !IsLoading);
            // Xóa: Không còn khởi tạo lệnh chọn phân hệ trước khi đăng nhập.
            ToggleThemeCommand = new RelayCommand<object>(_ => ToggleTheme());
            ForgotPasswordCommand = new RelayCommand<object>(_ => ShowError("Vui lòng liên hệ quản trị viên hệ thống (SYS_ADMIN) để đặt lại mật khẩu tài khoản."));

            SeedDefaultOptions();
            SwitchToPasswordModeCommand = new RelayCommand<object>(_ => SetLoginMode(0));
            SwitchToQrModeCommand = new RelayCommand<object>(_ => SetLoginMode(1));
            SwitchToKioskModeCommand = new RelayCommand<object>(_ => SetLoginMode(2));
            RefreshQrLoginCommand = new RelayCommand<object>(_ => _ = StartQrLoginSessionAsync());
            KioskCheckInCommand = new RelayCommand<object>(_ => _ = ExecuteKioskPunchAsync("CheckIn"));
            KioskCheckOutCommand = new RelayCommand<object>(_ => _ = ExecuteKioskPunchAsync("CheckOut"));

            LoadSavedPreferences();

            ThemeManager.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeToggleText));
        }

        private void SeedDefaultOptions()
        {
            CompanyOptions.Add(new En_CompanyOption
            {
                CompanyId = "CMP_A",
                CompanyCode = "CMP_A",
                DisplayName = "Tổng công ty A",
                LoginDisplayText = "Tổng công ty A — Quyền xem toàn tập đoàn",
                ShellDisplayText = "Tổng công ty A (A + AB + AC)"
            });
            CompanyOptions.Add(new En_CompanyOption
            {
                CompanyId = "CMP_AB",
                CompanyCode = "CMP_AB",
                DisplayName = "Công ty con AB",
                LoginDisplayText = "Công ty con AB — Khối Công nghệ & Sản phẩm",
                ShellDisplayText = "Công ty con AB"
            });
            CompanyOptions.Add(new En_CompanyOption
            {
                CompanyId = "CMP_AC",
                CompanyCode = "CMP_AC",
                DisplayName = "Công ty con AC",
                LoginDisplayText = "Công ty con AC — Khối Vận hành & Logistics",
                ShellDisplayText = "Công ty con AC"
            });

            // Xóa: Bỏ dữ liệu khởi tạo cho các thẻ chọn phân hệ.

            SelectedCompany = CompanyOptions[0];
            // Xóa: Bỏ phân hệ mặc định trước đây chọn sẵn trên màn hình đăng nhập.
        }

        private void LoadSavedPreferences()
        {
            En_LoginPreference pref = HrmPreferenceStore.Load();
            RememberMe = pref.RememberMe;
            if (pref.RememberMe && !string.IsNullOrWhiteSpace(pref.UsernameOrEmail))
                UsernameOrEmail = pref.UsernameOrEmail;

            In_CompanyOption? savedComp = CompanyOptions.FirstOrDefault(c => string.Equals(c.CompanyId, pref.PreferredCompanyId, StringComparison.OrdinalIgnoreCase));
            if (savedComp is not null)
                SelectedCompany = savedComp;

            // Xóa: Không khôi phục phân hệ đã lưu; phân hệ được chọn theo quyền sau khi xác thực.
        }

        // Xóa: Bỏ hàm OnSelectModule vì màn hình đăng nhập không còn xử lý việc chọn phân hệ.

        private void ToggleTheme()
        {
            ApplicationTheme next = ThemeManager.CurrentTheme == ApplicationTheme.Dark
                ? ApplicationTheme.Light
                : ApplicationTheme.Dark;
            ThemeManager.Apply(next);
            OnPropertyChanged(nameof(ThemeToggleText));
            SavePreferences();
        }

        private async Task ExecuteLoginAsync()
        {
            ClearError();

            if (string.IsNullOrWhiteSpace(UsernameOrEmail))
            {
                ShowError("Vui lòng nhập tên đăng nhập hoặc email.");
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ShowError("Vui lòng nhập mật khẩu.");
                return;
            }

            IsLoading = true;
            try
            {
                In_Login loginRequest = new En_Login
                {
                    UsernameOrEmail = UsernameOrEmail.Trim(),
                    Password = Password,
                    DeviceInfo = $"Contellation.WPF/{Environment.MachineName}"
                };

                In_LoginResponse loginResp = await _apiClient.LoginAsync(loginRequest);

                // Xóa mật khẩu khỏi bộ nhớ ViewModel ngay sau khi xác thực thành công.
                Password = string.Empty;

                // Sửa: Tự mở HRM nếu được cấp quyền, nếu không thì mở phân hệ đầu tiên tài khoản được phép sử dụng.
                // Vẫn tải danh sách phân hệ từ API để cập nhật quyền mới nhất vào phiên làm việc.
                try
                {
                    await _apiClient.GetMyModulesAsync();
                }
                catch
                {
                    // Dùng AllowedModules có sẵn trong JWT login response nếu /me/modules chưa sẵn sàng.
                }

                IReadOnlyList<string> effectiveModules = _session.AllowedModules;
                string chosenModule = "HRM";
                if (effectiveModules.Count > 0 && !effectiveModules.Contains("HRM", StringComparer.OrdinalIgnoreCase))
                {
                    // Sửa: Chọn phân hệ theo thứ tự của menu chính; nếu tài khoản chỉ có phân hệ khác thì mở phân hệ đó.
                    string[] knownModules = { "HRM", "CRM" };
                    chosenModule = knownModules.FirstOrDefault(code => effectiveModules.Contains(code, StringComparer.OrdinalIgnoreCase))
                        ?? effectiveModules[0];
                }
                _session.ActiveModuleCode = chosenModule;

                // Kiểm tra danh sách công ty được phép xem và tự chuyển nếu người dùng chọn công ty con cụ thể.
                string desiredCompanyId = SelectedCompany?.CompanyId ?? loginResp.ActiveCompanyId;
                try
                {
                    var (activeComp, accessibleCompanies) = await _apiClient.GetMyCompaniesAsync();
                    bool canAccessDesired = accessibleCompanies.Any(c => string.Equals(c.Id, desiredCompanyId, StringComparison.OrdinalIgnoreCase));
                    if (canAccessDesired && !string.Equals(activeComp, desiredCompanyId, StringComparison.OrdinalIgnoreCase))
                    {
                        await _apiClient.SwitchCompanyAsync(desiredCompanyId);
                    }
                }
                catch
                {
                    // Giữ nguyên ActiveCompanyId từ phiên đăng nhập nếu không chuyển công ty được.
                }

                SavePreferences();
                // Thêm mới: Hiện Toast thành công khi đăng nhập hợp lệ.
                _toast.Clear();
                _toast.Success($"Đăng nhập thành công ({_session.Username}).", "Contellation"); // Sửa: Thông báo sau đăng nhập dùng tên chung của nền tảng.
                LoginSucceeded?.Invoke(this, EventArgs.Empty);
            }
            catch (HrmApiException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError($"Không thể đăng nhập: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void SavePreferences()
        {
            HrmPreferenceStore.Save(new En_LoginPreference
            {
                RememberMe = RememberMe,
                UsernameOrEmail = RememberMe ? UsernameOrEmail.Trim() : string.Empty,
                PreferredCompanyId = SelectedCompany?.CompanyId ?? "CMP_A",
                // Xóa: Không lưu phân hệ chọn trước khi đăng nhập nữa; vẫn lưu tên đăng nhập, công ty và giao diện.
                IsDarkTheme = ThemeManager.CurrentTheme == ApplicationTheme.Dark
            });
        }

        private void ShowError(string message)
        {
            ErrorMessage = message;
            HasError = true;
            // Thay đổi: Hiển thị thông báo lỗi đăng nhập bằng Toast nổi thay vì InfoBar inline.
            _toast.Show(message, ToastType.Error, "Thông báo", TimeSpan.FromSeconds(5));
        }

        private void ClearError()
        {
            if (HasError)
            {
                HasError = false;
                ErrorMessage = string.Empty;
            }
        }

        // Thêm mới: Chuyển chế độ Đăng nhập mật khẩu / Đăng nhập QR Mobile / Chấm công nhanh Kiosk.
        private void SetLoginMode(int mode)
        {
            _loginModeIndex = mode;
            OnPropertyChanged(nameof(IsPasswordLoginMode));
            OnPropertyChanged(nameof(IsQrLoginMode));
            OnPropertyChanged(nameof(IsKioskMode));
            if (mode == 1)
                _ = StartQrLoginSessionAsync();
            else
                StopQrLoginPolling();
        }

        private void StopQrLoginPolling()
        {
            _qrPollCts?.Cancel();
            _qrPollCts?.Dispose();
            _qrPollCts = null;
            if (_qrCountdownTimer is not null)
            {
                _qrCountdownTimer.Stop();
                _qrCountdownTimer = null;
            }
        }

        private async Task StartQrLoginSessionAsync()
        {
            StopQrLoginPolling();
            QrLoginStatusText = "Đang tạo mã QR đăng nhập...";
            try
            {
                var (token, _, pngBase64, lifetime) = await _apiClient.CreateLoginQrAsync(SelectedCompany?.CompanyId);
                _qrLoginToken = token;
                QrLoginImage = DecodeQrBase64(pngBase64);
                QrLoginCountdownSeconds = lifetime;
                QrLoginStatusText = $"Mở ứng dụng Contellation Mobile → Quét QR để đăng nhập ({lifetime}s).";

                _qrCountdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _qrCountdownTimer.Tick += (_, _) =>
                {
                    if (QrLoginCountdownSeconds > 0) QrLoginCountdownSeconds--;
                    if (QrLoginCountdownSeconds == 0)
                    {
                        QrLoginStatusText = "Mã QR đã hết hạn. Nhấn 'Tạo mã QR mới' để thử lại.";
                        StopQrLoginPolling();
                    }
                };
                _qrCountdownTimer.Start();

                _qrPollCts = new CancellationTokenSource();
                _ = PollQrLoginLoopAsync(token, _qrPollCts.Token);
            }
            catch (Exception ex)
            {
                QrLoginStatusText = $"Không thể tạo mã QR: {ex.Message}";
                _toast.Error("Lỗi tạo mã QR đăng nhập", ex.Message);
            }
        }

        private async Task PollQrLoginLoopAsync(string token, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(2000, ct);
                    var (status, login, msg) = await _apiClient.PollLoginQrAsync(token, ct);
                    if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase) && login is not null)
                    {
                        StopQrLoginPolling();
                        try { await _apiClient.GetMyModulesAsync(ct); } catch { }
                        IReadOnlyList<string> effectiveModules = _session.AllowedModules;
                        string chosenModule = effectiveModules.Count > 0 && !effectiveModules.Any(m => string.Equals(m, "HRM", StringComparison.OrdinalIgnoreCase))
                            ? effectiveModules[0]
                            : "HRM";
                        _session.ActiveModuleCode = chosenModule;
                        _toast.Success($"Đăng nhập QR thành công ({login.Username})", "Đăng nhập QR");
                        LoginSucceeded?.Invoke(this, EventArgs.Empty);
                        return;
                    }
                    if (string.Equals(status, "Expired", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Consumed", StringComparison.OrdinalIgnoreCase))
                    {
                        QrLoginStatusText = msg ?? "Mã QR đã hết hạn.";
                        StopQrLoginPolling();
                        return;
                    }
                }
                catch (OperationCanceledException) { return; }
                catch { /* Bỏ qua lỗi mạng tạm thời khi hỏi vòng lặp poll */ }
            }
        }

        private async Task ExecuteKioskPunchAsync(string action)
        {
            if (string.IsNullOrWhiteSpace(UsernameOrEmail) || string.IsNullOrWhiteSpace(Password))
            {
                _toast.Warning("Vui lòng nhập tên đăng nhập và mật khẩu để chấm công.", "Chấm công Kiosk");
                return;
            }
            IsLoading = true;
            try
            {
                string msg = await _apiClient.KioskLoginPunchAsync(new En_KioskPunchRequest
                {
                    UsernameOrEmail = UsernameOrEmail.Trim(),
                    Password = Password,
                    Action = action,
                    Note = "Chấm công trực tiếp tại màn hình đăng nhập Desktop"
                });
                Password = string.Empty;
                KioskStatusText = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                _toast.Success(msg, "Chấm công thành công");
            }
            catch (Exception ex)
            {
                KioskStatusText = $"Lỗi: {ex.Message}";
                _toast.Error(ex.Message, "Chấm công thất bại");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private static ImageSource? DecodeQrBase64(string? base64)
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
