// Thêm mới: ViewModel màn hình 01.1 Đăng nhập (Multi-Company & Module), nối thẳng API POST /api/hrm/auth/login, me/companies, switch-company và me/modules.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Themes;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Themes;
using Contellation.General;
using DTO.Authentication;
using DTO.Interfaces.Authentication;
using System.Collections.ObjectModel;
using Systems.Interfaces;
using Systems.ViewModels.Models;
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
        private In_ModuleOption? _selectedModule;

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
            : $"Đăng nhập vào {SelectedModule?.ShortName ?? "HRM"}";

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

        public ObservableCollection<In_ModuleOption> ModuleOptions { get; } = new();

        public In_ModuleOption? SelectedModule
        {
            get => _selectedModule;
            set
            {
                if (SetProperty(ref _selectedModule, value))
                {
                    foreach (In_ModuleOption mod in ModuleOptions)
                        mod.IsSelected = ReferenceEquals(mod, value);
                    OnPropertyChanged(nameof(SubmitButtonText));
                }
            }
        }

        public IRelayCommand LoginCommand => _loginCommand;
        public IRelayCommand SelectModuleCommand { get; }
        public IRelayCommand ToggleThemeCommand { get; }
        public IRelayCommand ForgotPasswordCommand { get; }

        public event EventHandler? LoginSucceeded;

        public LoginViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmApiConfig config, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _config = config;
            _toast = toastService ?? ToastService.Default;

            _loginCommand = new RelayCommand<object>(_ => _ = ExecuteLoginAsync(), _ => !IsLoading);
            SelectModuleCommand = new RelayCommand<object>(OnSelectModule);
            ToggleThemeCommand = new RelayCommand<object>(_ => ToggleTheme());
            ForgotPasswordCommand = new RelayCommand<object>(_ => ShowError("Vui lòng liên hệ quản trị viên hệ thống (SYS_ADMIN) để đặt lại mật khẩu tài khoản."));

            SeedDefaultOptions();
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

            ModuleOptions.Add(new En_ModuleOption
            {
                ModuleCode = "HRM",
                DisplayName = "HRM — Nhân sự",
                ShortName = "HRM",
                StatusText = "Đã cấp quyền ✓",
                IsAllowed = true,
                IsSelected = true
            });
            ModuleOptions.Add(new En_ModuleOption
            {
                ModuleCode = "CRM",
                DisplayName = "CRM — Khách hàng",
                ShortName = "CRM",
                StatusText = "Đã cấp quyền ✓",
                IsAllowed = true,
                IsSelected = false
            });

            SelectedCompany = CompanyOptions[0];
            SelectedModule = ModuleOptions[0];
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

            In_ModuleOption? savedMod = ModuleOptions.FirstOrDefault(m => string.Equals(m.ModuleCode, pref.PreferredModuleCode, StringComparison.OrdinalIgnoreCase));
            if (savedMod is not null)
                SelectedModule = savedMod;
        }

        private void OnSelectModule(object? parameter)
        {
            if (parameter is In_ModuleOption mod && mod.IsAllowed)
            {
                SelectedModule = mod;
                return;
            }

            if (parameter is string code)
            {
                In_ModuleOption? found = ModuleOptions.FirstOrDefault(m => string.Equals(m.ModuleCode, code, StringComparison.OrdinalIgnoreCase) && m.IsAllowed);
                if (found is not null)
                    SelectedModule = found;
            }
        }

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

                // Kiểm tra quyền truy cập phân hệ người dùng đã chọn trên thẻ ModulePicker.
                string chosenModule = SelectedModule?.ModuleCode ?? "HRM";
                List<En_AppModule> allowedModules = new();
                try
                {
                    allowedModules = await _apiClient.GetMyModulesAsync();
                }
                catch
                {
                    // Dùng AllowedModules có sẵn trong JWT login response nếu /me/modules chưa sẵn sàng.
                }

                IReadOnlyList<string> effectiveModules = _session.AllowedModules;
                if (effectiveModules.Count > 0 && !effectiveModules.Contains(chosenModule, StringComparer.OrdinalIgnoreCase))
                {
                    // Cập nhật trạng thái thẻ phân hệ cho người dùng thấy rõ quyền thật của tài khoản.
                    foreach (In_ModuleOption opt in ModuleOptions)
                    {
                        bool allowed = effectiveModules.Any(x => string.Equals(x, opt.ModuleCode, StringComparison.OrdinalIgnoreCase));
                        opt.IsAllowed = allowed;
                        opt.StatusText = allowed ? "Đã cấp quyền ✓" : "Chưa cấp quyền";
                    }

                    chosenModule = effectiveModules[0];
                    SelectedModule = ModuleOptions.FirstOrDefault(m => string.Equals(m.ModuleCode, chosenModule, StringComparison.OrdinalIgnoreCase))
                                     ?? SelectedModule;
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
                _toast.Success($"Đăng nhập thành công ({_session.Username}).", "Contellation HRM");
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
                PreferredModuleCode = SelectedModule?.ModuleCode ?? "HRM",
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
    }
}
