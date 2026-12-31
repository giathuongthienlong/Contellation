// Thêm mới: ViewModel màn hình đăng nhập Mobile có chọn công ty, cấu hình máy chủ API và đổi giao diện Sáng/Tối.
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Maui.Themes;
using Contellation.Mobile.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Điều phối đăng nhập cho Contellation.Mobile, đồng bộ trải nghiệm chọn công ty với Desktop WPF.
    /// </summary>
    public sealed class LoginViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly MobileSessionStore _session;
        private string _username = "admin";
        private string _password = string.Empty;
        private string _selectedCompanyOption = "CMP_A - Công ty mẹ A";
        private string _apiBaseUrl;
        private bool _isDarkTheme;

        public LoginViewModel(MobileHrmApiClient api, MobileSessionStore session)
        {
            _api = api;
            _session = session;
            _apiBaseUrl = _session.ApiBaseUrl;
            _isDarkTheme = ThemeManager.CurrentTheme == ApplicationTheme.Dark;

            CompanyOptions = new ObservableCollection<string>
            {
                "CMP_A - Công ty mẹ A",
                "CMP_AB - Công ty con AB",
                "CMP_AC - Công ty con AC"
            };

            string preferred = _session.PreferredCompanyId;
            string? match = CompanyOptions.FirstOrDefault(c => c.StartsWith(preferred + " ", StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                _selectedCompanyOption = match;
            }

            LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
            ToggleThemeCommand = new Command(ToggleTheme);
        }

        public ObservableCollection<string> CompanyOptions { get; }

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string SelectedCompanyOption
        {
            get => _selectedCompanyOption;
            set => SetProperty(ref _selectedCompanyOption, value);
        }

        public string ApiBaseUrl
        {
            get => _apiBaseUrl;
            set => SetProperty(ref _apiBaseUrl, value);
        }

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set => SetProperty(ref _isDarkTheme, value);
        }

        public string ThemeButtonText => IsDarkTheme ? "Chuyển sang giao diện Sáng" : "Chuyển sang giao diện Tối";

        public ICommand LoginCommand { get; }
        public ICommand ToggleThemeCommand { get; }

        /// <summary>Sự kiện báo cho App chuyển sang AppShell chính sau khi đăng nhập thành công.</summary>
        public event Action? LoginSucceeded;

        private void ToggleTheme()
        {
            ApplicationTheme next = ThemeManager.CurrentTheme == ApplicationTheme.Dark
                ? ApplicationTheme.Light
                : ApplicationTheme.Dark;
            ThemeManager.Apply(next);
            IsDarkTheme = next == ApplicationTheme.Dark;
            OnPropertyChanged(nameof(ThemeButtonText));
        }

        private async Task LoginAsync()
        {
            if (IsBusy)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                SetStatus("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", isError: true);
                return;
            }

            try
            {
                IsBusy = true;
                SetStatus("Đang kết nối máy chủ Contellation...");
                _session.ApiBaseUrl = ApiBaseUrl;

                string companyId = SelectedCompanyOption.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "CMP_A";
                await _api.LoginAsync(Username, Password, companyId);

                SetStatus("Đăng nhập thành công.");
                LoginSucceeded?.Invoke();
            }
            catch (Exception ex)
            {
                SetStatus($"Đăng nhập thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
