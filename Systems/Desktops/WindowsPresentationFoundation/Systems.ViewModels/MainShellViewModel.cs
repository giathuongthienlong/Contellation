// Thêm mới: ViewModel khung chính 01.2 Main Shell — điều hướng cây menu từ /api/hrm/menus/my, chuyển đổi đa công ty qua switch-company, chuyển đổi phân hệ HRM/CRM và đăng xuất.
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
    /// ViewModel điều phối khung chính 01.2 Main Shell &amp; Dashboard theo thiết kế Figma.
    /// </summary>
    public sealed class MainShellViewModel : OnChanged, In_MainShellViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;

        private bool _isInitializing;
        private bool _isBusy;
        private bool _hasShellError;
        private string _shellErrorMessage = string.Empty;
        private string _breadcrumbText = "Trang chủ / Tổng quan HRM";
        private string _currentUserDisplayText = string.Empty;
        private string _userInitials = "AD";
        private bool _isDashboardSelected = true;
        private In_ModuleOption? _selectedModule;
        private In_CompanyOption? _selectedCompany;
        private In_SidebarNavItem? _selectedMenuItem;

        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
        public bool HasShellError { get => _hasShellError; set => SetProperty(ref _hasShellError, value); }
        public string ShellErrorMessage { get => _shellErrorMessage; set => SetProperty(ref _shellErrorMessage, value); }
        public string BreadcrumbText { get => _breadcrumbText; set => SetProperty(ref _breadcrumbText, value); }
        public string CurrentUserDisplayText { get => _currentUserDisplayText; set => SetProperty(ref _currentUserDisplayText, value); }
        public string UserInitials { get => _userInitials; set => SetProperty(ref _userInitials, value); }
        public bool IsDashboardSelected { get => _isDashboardSelected; set => SetProperty(ref _isDashboardSelected, value); }

        public string ThemeToggleText => ThemeManager.CurrentTheme == ApplicationTheme.Dark
            ? "Giao diện: Tối 🌙"
            : "Giao diện: Sáng ☀";

        public ObservableCollection<In_ModuleOption> Modules { get; } = new();

        public In_ModuleOption? SelectedModule
        {
            get => _selectedModule;
            set
            {
                if (SetProperty(ref _selectedModule, value) && value is not null)
                {
                    foreach (In_ModuleOption m in Modules)
                        m.IsSelected = ReferenceEquals(m, value);
                }
            }
        }

        public ObservableCollection<In_CompanyOption> Companies { get; } = new();

        public In_CompanyOption? SelectedCompany
        {
            get => _selectedCompany;
            set
            {
                In_CompanyOption? previous = _selectedCompany;
                if (SetProperty(ref _selectedCompany, value) && !_isInitializing && value is not null && !string.Equals(previous?.CompanyId, value.CompanyId, StringComparison.OrdinalIgnoreCase))
                {
                    _ = SwitchCompanyAsync(value.CompanyId);
                }
            }
        }

        public ObservableCollection<In_SidebarSection> SidebarSections { get; } = new();

        public In_SidebarNavItem? SelectedMenuItem
        {
            get => _selectedMenuItem;
            set
            {
                if (SetProperty(ref _selectedMenuItem, value))
                {
                    foreach (In_SidebarNavItem item in SidebarSections.SelectMany(s => s.Items))
                        item.IsSelected = ReferenceEquals(item, value);

                    IsDashboardSelected = HrmMenuTreeHelper.IsDashboardItem(value);
                    UpdateBreadcrumb();
                }
            }
        }

        public In_DashboardViewModel Dashboard { get; }

        public IRelayCommand SelectModuleCommand { get; }
        public IRelayCommand SelectMenuCommand { get; }
        public IRelayCommand ToggleThemeCommand { get; }
        public IRelayCommand LogoutCommand { get; }

        public event EventHandler? LoggedOut;

        public MainShellViewModel(
            In_HrmApiClient apiClient,
            In_HrmSessionStore session,
            In_DashboardViewModel dashboard)
        {
            _apiClient = apiClient;
            _session = session;
            Dashboard = dashboard;

            SelectModuleCommand = new RelayCommand<object>(p => _ = OnSelectModuleAsync(p));
            SelectMenuCommand = new RelayCommand<object>(OnSelectMenu);
            ToggleThemeCommand = new RelayCommand<object>(_ => ToggleTheme());
            LogoutCommand = new RelayCommand<object>(_ => _ = ExecuteLogoutAsync());

            ThemeManager.ThemeChanged += (_, _) => OnPropertyChanged(nameof(ThemeToggleText));
        }

        public async Task InitializeAsync(CancellationToken ct = default)
        {
            _isInitializing = true;
            IsBusy = true;
            HasShellError = false;
            ShellErrorMessage = string.Empty;

            try
            {
                RefreshUserBanner();
                await LoadCompaniesAndModulesAsync(ct);
                await LoadMenusAsync(_session.ActiveModuleCode, ct);
                await Dashboard.LoadAsync(ct);
                UpdateBreadcrumb();
            }
            catch (HrmApiException ex)
            {
                ShellErrorMessage = ex.Message;
                HasShellError = true;
            }
            catch (Exception ex)
            {
                ShellErrorMessage = $"Lỗi khởi tạo giao diện chính: {ex.Message}";
                HasShellError = true;
            }
            finally
            {
                _isInitializing = false;
                IsBusy = false;
            }
        }

        private void RefreshUserBanner()
        {
            string roleCode = _session.Roles.FirstOrDefault()?.RoleCode ?? "USER";
            string name = string.IsNullOrWhiteSpace(_session.Username) ? "Người dùng" : _session.Username;
            CurrentUserDisplayText = $"{name} ({roleCode})";
            UserInitials = name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
        }

        private async Task LoadCompaniesAndModulesAsync(CancellationToken ct)
        {
            try
            {
                await _apiClient.GetMyCompaniesAsync(ct);
            }
            catch
            {
                // Dùng danh sách công ty đã có sẵn trong JWT login response nếu lỗi mạng tạm thời.
            }

            try
            {
                await _apiClient.GetMyModulesAsync(ct);
            }
            catch
            {
                // Dùng AllowedModules từ JWT login response.
            }

            Companies.Clear();
            IReadOnlyList<In_Company> accessible = _session.AccessibleCompanies;
            foreach (In_Company comp in accessible)
            {
                string shortCodes = accessible.Count > 1 && comp.HierarchyLevel == 0
                    ? $" ({string.Join(" + ", accessible.Select(c => c.CompanyCode.Replace("CMP_", "", StringComparison.OrdinalIgnoreCase)))})"
                    : string.Empty;

                Companies.Add(new En_CompanyOption
                {
                    CompanyId = comp.Id,
                    CompanyCode = comp.CompanyCode,
                    DisplayName = comp.DisplayName,
                    LoginDisplayText = comp.DisplayName,
                    ShellDisplayText = $"🏢 {comp.DisplayName}{shortCodes}"
                });
            }

            SelectedCompany = Companies.FirstOrDefault(c => string.Equals(c.CompanyId, _session.ActiveCompanyId, StringComparison.OrdinalIgnoreCase))
                              ?? Companies.FirstOrDefault();

            Modules.Clear();
            IReadOnlyList<string> allowed = _session.AllowedModules;
            string[] knownModules = { "HRM", "CRM" };
            foreach (string code in knownModules)
            {
                bool isAllowed = allowed.Count == 0 || allowed.Contains(code, StringComparer.OrdinalIgnoreCase);
                Modules.Add(new En_ModuleOption
                {
                    ModuleCode = code,
                    ShortName = code,
                    DisplayName = code == "HRM" ? "HRM — Nhân sự" : "CRM — Khách hàng",
                    StatusText = isAllowed ? "Đã cấp quyền ✓" : "Chưa cấp quyền",
                    IsAllowed = isAllowed,
                    IsSelected = string.Equals(code, _session.ActiveModuleCode, StringComparison.OrdinalIgnoreCase)
                });
            }

            SelectedModule = Modules.FirstOrDefault(m => m.IsSelected) ?? Modules.FirstOrDefault(m => m.IsAllowed);
        }

        private async Task LoadMenusAsync(string moduleCode, CancellationToken ct)
        {
            List<En_UserMenuTreeNode> apiNodes = new();
            try
            {
                apiNodes = await _apiClient.GetMyMenusAsync(moduleCode, ct);
            }
            catch (HrmApiException ex)
            {
                ShellErrorMessage = $"Không tải được cây menu từ API: {ex.Message}";
                HasShellError = true;
            }

            List<In_SidebarSection> sections = HrmMenuTreeHelper.BuildSections(apiNodes, moduleCode);
            SidebarSections.Clear();
            foreach (In_SidebarSection sec in sections)
                SidebarSections.Add(sec);

            SelectedMenuItem = SidebarSections.SelectMany(s => s.Items).FirstOrDefault(HrmMenuTreeHelper.IsDashboardItem)
                               ?? SidebarSections.SelectMany(s => s.Items).FirstOrDefault();
        }

        private async Task SwitchCompanyAsync(string companyId)
        {
            IsBusy = true;
            HasShellError = false;
            try
            {
                await _apiClient.SwitchCompanyAsync(companyId);
                await LoadMenusAsync(_session.ActiveModuleCode, CancellationToken.None);
                await Dashboard.LoadAsync();
                UpdateBreadcrumb();
            }
            catch (HrmApiException ex)
            {
                ShellErrorMessage = ex.Message;
                HasShellError = true;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task OnSelectModuleAsync(object? parameter)
        {
            In_ModuleOption? target = parameter as In_ModuleOption
                ?? Modules.FirstOrDefault(m => string.Equals(m.ModuleCode, parameter as string, StringComparison.OrdinalIgnoreCase));

            if (target is null)
                return;

            if (!target.IsAllowed)
            {
                ShellErrorMessage = $"Tài khoản hiện tại không được cấp quyền truy cập phân hệ {target.ShortName}.";
                HasShellError = true;
                return;
            }

            HasShellError = false;
            SelectedModule = target;
            _session.ActiveModuleCode = target.ModuleCode;

            IsBusy = true;
            try
            {
                await LoadMenusAsync(target.ModuleCode, CancellationToken.None);
                if (string.Equals(target.ModuleCode, "HRM", StringComparison.OrdinalIgnoreCase))
                    await Dashboard.LoadAsync();
                UpdateBreadcrumb();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OnSelectMenu(object? parameter)
        {
            if (parameter is In_SidebarNavItem item)
                SelectedMenuItem = item;
        }

        private void ToggleTheme()
        {
            ApplicationTheme next = ThemeManager.CurrentTheme == ApplicationTheme.Dark
                ? ApplicationTheme.Light
                : ApplicationTheme.Dark;
            ThemeManager.Apply(next);
            OnPropertyChanged(nameof(ThemeToggleText));
        }

        private async Task ExecuteLogoutAsync()
        {
            IsBusy = true;
            try
            {
                await _apiClient.LogoutAsync();
            }
            finally
            {
                IsBusy = false;
                LoggedOut?.Invoke(this, EventArgs.Empty);
            }
        }

        private void UpdateBreadcrumb()
        {
            string module = _session.ActiveModuleCode;
            if (IsDashboardSelected)
            {
                BreadcrumbText = $"Trang chủ / Tổng quan {module} — Kỳ công {Dashboard.PeriodLabel}";
            }
            else
            {
                BreadcrumbText = $"Trang chủ / {module} / {SelectedMenuItem?.DisplayName ?? "Chức năng"}";
            }
        }
    }
}
