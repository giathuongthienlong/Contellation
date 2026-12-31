using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Systems.Interfaces.Enums;
// Thêm mới: ViewModel khung chính 01.2 Main Shell — điều hướng cây menu từ /api/hrm/menus/my, chuyển đổi đa công ty qua switch-company, chuyển đổi phân hệ HRM/CRM và đăng xuất.
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Themes;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Themes;
using Contellation.General;
using DTO.Authentication;
using DTO.Interfaces.Authentication;
using System.Collections.ObjectModel;
using System.IO;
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
        // Thêm mới: Dịch vụ Toast thay thế InfoBar thông báo hệ thống ở khung chính.
        private readonly In_ToastService _toast;
        // Thêm mới: Dịch vụ mở Dialog Contellation.Custom cho 02.2 Hồ sơ chi tiết và 02.3 Lý lịch trích ngang.
        private readonly In_HrmDialogService _dialogService;

        private bool _isInitializing;
        private bool _isBusy;
        private bool _hasShellError;
        private string _shellErrorMessage = string.Empty;
        private string _breadcrumbText = "Trang chủ / Tổng quan HRM";
        private string _currentUserDisplayText = string.Empty;
        private string _userInitials = "AD";
        private bool _isDashboardSelected = true;
        // Thêm mới: Trạng thái màn hình Core HRM đang mở trong vùng nội dung chính.
        private E_HrmScreenKey _activeScreen = E_HrmScreenKey.Dashboard;
        private In_ModuleOption? _selectedModule;
        private In_CompanyOption? _selectedCompany;
        // Thêm mới: Trạng thái thu gọn thanh menu trái, được nhớ trong phiên và lưu lại cho lần mở sau.
        private bool _isSidebarCollapsed;
        private In_SidebarNavItem? _selectedMenuItem;

        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
        public bool HasShellError { get => _hasShellError; set => SetProperty(ref _hasShellError, value); }
        public string ShellErrorMessage { get => _shellErrorMessage; set => SetProperty(ref _shellErrorMessage, value); }
        public string BreadcrumbText { get => _breadcrumbText; set => SetProperty(ref _breadcrumbText, value); }
        public string CurrentUserDisplayText { get => _currentUserDisplayText; set => SetProperty(ref _currentUserDisplayText, value); }
        public string UserInitials { get => _userInitials; set => SetProperty(ref _userInitials, value); }
        public bool IsDashboardSelected { get => _isDashboardSelected; set => SetProperty(ref _isDashboardSelected, value); }
        public E_HrmScreenKey ActiveScreen
        {
            get => _activeScreen;
            private set
            {
                if (SetProperty(ref _activeScreen, value))
                {
                    IsDashboardSelected = value == E_HrmScreenKey.Dashboard;
                    OnPropertyChanged(nameof(IsEmployeeListSelected));
                    OnPropertyChanged(nameof(IsEmployeeDetailSelected));
                    OnPropertyChanged(nameof(IsEmployeeResumeSelected));
                    OnPropertyChanged(nameof(IsOrgChartSelected));
                    OnPropertyChanged(nameof(IsShiftSetupSelected));
                    OnPropertyChanged(nameof(IsScheduleAttendanceSelected));
                    OnPropertyChanged(nameof(IsAttendanceRequestsSelected));
                OnPropertyChanged(nameof(IsAttendanceDevicesSelected));
                OnPropertyChanged(nameof(IsAttendanceKioskQrSelected));
                    OnPropertyChanged(nameof(IsTodoKanbanSelected));
                    OnPropertyChanged(nameof(IsPayrollVnSelected));
                    OnPropertyChanged(nameof(IsKpiEvaluationSelected));
                    OnPropertyChanged(nameof(IsViolationsSelected));
                    OnPropertyChanged(nameof(IsRewardsSelected));
                    OnPropertyChanged(nameof(IsContractsAssetsTrainingSelected));
                    OnPropertyChanged(nameof(IsPermissionsSelected));
                    OnPropertyChanged(nameof(IsInternalChatSelected));
                    OnPropertyChanged(nameof(IsPermissionsFallbackSelected));
                }
            }
        }
        public bool IsEmployeeListSelected => ActiveScreen == E_HrmScreenKey.EmployeeList;
        public bool IsEmployeeDetailSelected => ActiveScreen == E_HrmScreenKey.EmployeeDetail;
        public bool IsEmployeeResumeSelected => ActiveScreen == E_HrmScreenKey.EmployeeResume;
        public bool IsOrgChartSelected => ActiveScreen == E_HrmScreenKey.OrgChart;
        public bool IsShiftSetupSelected => ActiveScreen == E_HrmScreenKey.ShiftSetup;
        public bool IsScheduleAttendanceSelected => ActiveScreen == E_HrmScreenKey.ScheduleAttendance;
        public bool IsAttendanceRequestsSelected => ActiveScreen == E_HrmScreenKey.AttendanceRequests;
        // Thêm mới: Cờ hiển thị màn hình 03.4 Máy chấm công & Wi-Fi và 03.5 Kiosk & QR chấm công.
        public bool IsAttendanceDevicesSelected => ActiveScreen == E_HrmScreenKey.AttendanceDevices;
        public bool IsAttendanceKioskQrSelected => ActiveScreen == E_HrmScreenKey.AttendanceKioskQr;
        // Thêm mới: Cờ hiển thị 8 màn hình Operations (04.1–06.2).
        public bool IsTodoKanbanSelected => ActiveScreen == E_HrmScreenKey.TodoKanban;
        public bool IsPayrollVnSelected => ActiveScreen == E_HrmScreenKey.PayrollVn;
        public bool IsKpiEvaluationSelected => ActiveScreen == E_HrmScreenKey.KpiEvaluation;
        public bool IsViolationsSelected => ActiveScreen == E_HrmScreenKey.Violations;
        public bool IsRewardsSelected => ActiveScreen == E_HrmScreenKey.Rewards;
        public bool IsContractsAssetsTrainingSelected => ActiveScreen == E_HrmScreenKey.ContractsAssetsTraining;
        public bool IsPermissionsSelected => ActiveScreen == E_HrmScreenKey.Permissions;
        public bool IsInternalChatSelected => ActiveScreen == E_HrmScreenKey.InternalChat;
        public bool IsPermissionsFallbackSelected => ActiveScreen == E_HrmScreenKey.PermissionsFallback;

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


        /// <summary>True khi thanh menu trái đang thu gọn thành dải hẹp.</summary>
        public bool IsSidebarCollapsed
        {
            get => _isSidebarCollapsed;
            set
            {
                if (SetProperty(ref _isSidebarCollapsed, value))
                {
                    OnPropertyChanged(nameof(SidebarWidth));
                    OnPropertyChanged(nameof(SidebarToggleText));
                    OnPropertyChanged(nameof(IsSidebarExpanded));
                    WriteSidebarCollapsed(value);
                }
            }
        }

        /// <summary>True khi thanh menu trái đang mở rộng.</summary>
        public bool IsSidebarExpanded => !IsSidebarCollapsed;

        /// <summary>Độ rộng thanh menu trái: 224 khi mở, 56 khi thu gọn.</summary>
        public double SidebarWidth => IsSidebarCollapsed ? 56 : 224;

        /// <summary>Ký hiệu nút ẩn/hiện menu.</summary>
        public string SidebarToggleText => IsSidebarCollapsed ? "»" : "«";

        /// <summary>Lệnh ẩn hoặc hiện thanh menu trái.</summary>
        public IRelayCommand ToggleSidebarCommand { get; }

        public ObservableCollection<In_CompanyOption> Companies { get; } = new();

        public In_CompanyOption? SelectedCompany
        {
            get => _selectedCompany;
            set
            {
                In_CompanyOption? previous = _selectedCompany;
                if (SetProperty(ref _selectedCompany, value) && !_isInitializing && value is not null && !string.Equals(previous?.CompanyId, value.CompanyId, StringComparison.OrdinalIgnoreCase))
                {
                    // Sửa: Đổi công ty ở thanh trên cùng sẽ đăng xuất phiên hiện tại và quay về màn hình đăng nhập để người dùng đăng nhập lại.
                    _ = SwitchCompanyAndLogoutAsync(value.DisplayName);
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

                    // Thay đổi: Chuyển ActiveScreen theo mục menu, áp dụng quyền từ API và tải dữ liệu màn hình đích.
                    E_HrmScreenKey target = HrmMenuTreeHelper.ResolveScreenKey(value);
                    ApplyMenuPermissions(value, target);
                    ActiveScreen = target;
                    UpdateBreadcrumb();
                    if (!_isInitializing)
                        _ = LoadActiveScreenAsync(target);
                }
            }
        }

        public In_DashboardViewModel Dashboard { get; }
        // Thêm mới: 7 ViewModel chức năng còn lại của trang 01 - Core HRM.
        public In_EmployeeListViewModel EmployeeList { get; }
        public In_EmployeeDetailViewModel EmployeeDetail { get; }
        public In_EmployeeResumeViewModel EmployeeResume { get; }
        public In_OrgChartViewModel OrgChart { get; }
        public In_ShiftSetupViewModel ShiftSetup { get; }
        public In_ScheduleAttendanceViewModel ScheduleAttendance { get; }
        public In_AttendanceRequestViewModel AttendanceRequests { get; }
        public In_AttendanceDevicesViewModel AttendanceDevices { get; }
        public In_AttendanceKioskQrViewModel AttendanceKioskQr { get; }
        // Thêm mới: 8 ViewModel trang 02 - Operations (04.1–06.2).
        public In_TodoKanbanViewModel TodoKanban { get; }
        public In_PayrollVnViewModel PayrollVn { get; }
        public In_KpiEvaluationViewModel KpiEvaluation { get; }
        public In_ViolationsViewModel Violations { get; }
        public In_RewardsViewModel Rewards { get; }
        public In_ContractsAssetsTrainingViewModel ContractsAssetsTraining { get; }
        public In_PermissionsViewModel Permissions { get; }
        public In_InternalChatViewModel InternalChat { get; }

        public IRelayCommand SelectModuleCommand { get; }
        public IRelayCommand SelectMenuCommand { get; }
        public IRelayCommand ToggleThemeCommand { get; }
        public IRelayCommand LogoutCommand { get; }

        public event EventHandler? LoggedOut;

        public MainShellViewModel(
            In_HrmApiClient apiClient,
            In_HrmSessionStore session,
            In_DashboardViewModel dashboard,
            In_EmployeeListViewModel employeeList,
            In_EmployeeDetailViewModel employeeDetail,
            In_EmployeeResumeViewModel employeeResume,
            In_OrgChartViewModel orgChart,
            In_ShiftSetupViewModel shiftSetup,
            In_ScheduleAttendanceViewModel scheduleAttendance,
            In_AttendanceRequestViewModel attendanceRequests,
            In_AttendanceDevicesViewModel attendanceDevices,
            In_AttendanceKioskQrViewModel attendanceKioskQr,
            In_TodoKanbanViewModel todoKanban,
            In_PayrollVnViewModel payrollVn,
            In_KpiEvaluationViewModel kpiEvaluation,
            In_ViolationsViewModel violations,
            In_RewardsViewModel rewards,
            In_ContractsAssetsTrainingViewModel contractsAssetsTraining,
            In_PermissionsViewModel permissions,
            In_InternalChatViewModel internalChat,
            In_ToastService? toastService = null,
            In_HrmDialogService? dialogService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            // Thêm mới: Khởi tạo dịch vụ hộp thoại để mở 02.2 và 02.3 dưới dạng Dialog.
            _dialogService = dialogService ?? new HrmDialogService();
            Dashboard = dashboard;
            EmployeeList = employeeList;
            EmployeeDetail = employeeDetail;
            EmployeeResume = employeeResume;
            OrgChart = orgChart;
            ShiftSetup = shiftSetup;
            ScheduleAttendance = scheduleAttendance;
            AttendanceRequests = attendanceRequests;
            AttendanceDevices = attendanceDevices;
            AttendanceKioskQr = attendanceKioskQr;
            TodoKanban = todoKanban;
            PayrollVn = payrollVn;
            KpiEvaluation = kpiEvaluation;
            Violations = violations;
            Rewards = rewards;
            ContractsAssetsTraining = contractsAssetsTraining;
            Permissions = permissions;
            InternalChat = internalChat;

            // Sửa: Mở 02.2 Hồ sơ chi tiết và 02.3 Lý lịch trích ngang bằng Dialog của Contellation.Custom thay vì chuyển trang riêng; tự tải lại danh sách sau khi lưu.
            if (employeeList is EmployeeListViewModel empListVm)
            {
                empListVm.AddEmployeeRequested += () => _ = OpenEmployeeCreateDialogAsync();
                empListVm.OpenDetailRequested += id => _ = OpenEmployeeDetailDialogAsync(id);
                empListVm.OpenResumeRequested += id => _ = OpenEmployeeResumeDialogAsync(id);
            }
            if (employeeDetail is EmployeeDetailViewModel empDetailVm)
            {
                empDetailVm.BackToListRequested += () => _dialogService.CloseActiveDialog();
                empDetailVm.OpenResumeRequested += id => _ = OpenEmployeeResumeDialogAsync(id);
                empDetailVm.EmployeeSaved += () => _ = EmployeeList.LoadAsync();
            }
            if (employeeResume is EmployeeResumeViewModel empResumeVm)
            {
                empResumeVm.BackToDetailRequested += id => _ = OpenEmployeeDetailDialogAsync(id);
                empResumeVm.CloseRequested += () => _dialogService.CloseActiveDialog();
            }
            if (orgChart is OrgChartViewModel orgVm)
            {
                orgVm.SwitchCompanyRequested += companyId => _ = SwitchCompanyAndLogoutAsync(companyId);
                orgVm.OpenEmployeeDetailRequested += id => _ = OpenEmployeeDetailDialogAsync(id);
            }

            SelectModuleCommand = new RelayCommand<object>(p => _ = OnSelectModuleAsync(p));
            SelectMenuCommand = new RelayCommand<object>(OnSelectMenu);
            ToggleThemeCommand = new RelayCommand<object>(_ => ToggleTheme());
            // Thêm mới: Nút ẩn/hiện thanh menu trái.
            ToggleSidebarCommand = new RelayCommand<object>(_ => IsSidebarCollapsed = !IsSidebarCollapsed);
            _isSidebarCollapsed = ReadSidebarCollapsed();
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
                ShowShellError(ex.Message);
            }
            catch (Exception ex)
            {
                ShowShellError($"Lỗi khởi tạo giao diện chính: {ex.Message}");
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
                ShowShellError($"Không tải được cây menu từ API: {ex.Message}");
            }

            List<In_SidebarSection> sections = HrmMenuTreeHelper.BuildSections(apiNodes, moduleCode);
            SidebarSections.Clear();
            foreach (In_SidebarSection sec in sections)
                SidebarSections.Add(sec);

            SelectedMenuItem = SidebarSections.SelectMany(s => s.Items).FirstOrDefault(HrmMenuTreeHelper.IsDashboardItem)
                               ?? SidebarSections.SelectMany(s => s.Items).FirstOrDefault();
        }

        // Sửa: Khi người dùng chọn công ty khác trên thanh tiêu đề, gọi API đăng xuất, xóa toàn bộ token, hiện Toast thông báo và quay về màn hình đăng nhập.
        private async Task SwitchCompanyAndLogoutAsync(string? targetCompanyLabel)
        {
            IsBusy = true;
            HasShellError = false;
            try
            {
                _dialogService.CloseActiveDialog();
                await _apiClient.LogoutAsync();
            }
            finally
            {
                IsBusy = false;
            }

            string label = string.IsNullOrWhiteSpace(targetCompanyLabel) ? "công ty khác" : targetCompanyLabel.Trim();
            _toast.Info($"Đã đăng xuất để chuyển sang {label}. Vui lòng đăng nhập lại.", "Đổi công ty");
            LoggedOut?.Invoke(this, EventArgs.Empty);
        }

        private async Task OnSelectModuleAsync(object? parameter)
        {
            In_ModuleOption? target = parameter as In_ModuleOption
                ?? Modules.FirstOrDefault(m => string.Equals(m.ModuleCode, parameter as string, StringComparison.OrdinalIgnoreCase));

            if (target is null)
                return;

            if (!target.IsAllowed)
            {
                string msg = $"Tài khoản hiện tại không được cấp quyền truy cập phân hệ {target.ShortName}.";
                ShellErrorMessage = msg;
                HasShellError = true;
                // Thay đổi: Báo thiếu quyền truy cập phân hệ bằng Toast cảnh báo.
                _toast.Warning(msg, "Phân quyền phân hệ");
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


        /// <summary>Đọc trạng thái thu gọn menu đã lưu. Lỗi đọc thì mở rộng như mặc định.</summary>
        private static bool ReadSidebarCollapsed()
        {
            try
            {
                string path = SidebarSettingsPath();
                return File.Exists(path) && string.Equals(File.ReadAllText(path).Trim(), "1", StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Lưu trạng thái thu gọn menu vào thư mục dữ liệu cục bộ của người dùng.</summary>
        private static void WriteSidebarCollapsed(bool collapsed)
        {
            try
            {
                string path = SidebarSettingsPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, collapsed ? "1" : "0");
            }
            catch
            {
                // Bỏ qua nếu không ghi được, trạng thái vẫn giữ trong phiên hiện tại.
            }
        }

        /// <summary>Đường dẫn tệp lưu trạng thái ẩn/hiện menu trái.</summary>
        private static string SidebarSettingsPath()
            => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contellation", "hrm-sidebar.txt");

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
                // Thêm mới: Đóng mọi Dialog đang mở trước khi đăng xuất để không còn lớp phủ trên màn hình đăng nhập.
                _dialogService.CloseActiveDialog();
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

        // Thêm mới: Áp dụng cờ quyền CanView/CanCreate/CanUpdate/CanDelete/CanApprove từ /api/hrm/menus/my xuống ViewModel đích.
        private void ApplyMenuPermissions(In_SidebarNavItem? item, E_HrmScreenKey screen)
        {
            if (item is null) return;
            switch (screen)
            {
                case E_HrmScreenKey.EmployeeList: EmployeeList.ApplyPermissions(item); break;
                case E_HrmScreenKey.EmployeeDetail: EmployeeDetail.ApplyPermissions(item); break;
                case E_HrmScreenKey.ShiftSetup: ShiftSetup.ApplyPermissions(item); break;
                case E_HrmScreenKey.ScheduleAttendance: ScheduleAttendance.ApplyPermissions(item); break;
                case E_HrmScreenKey.AttendanceRequests: AttendanceRequests.ApplyPermissions(item); break;
                case E_HrmScreenKey.TodoKanban: TodoKanban.ApplyPermissions(item); break;
                case E_HrmScreenKey.PayrollVn: PayrollVn.ApplyPermissions(item); break;
                case E_HrmScreenKey.KpiEvaluation: KpiEvaluation.ApplyPermissions(item); break;
                case E_HrmScreenKey.Violations: Violations.ApplyPermissions(item); break;
                case E_HrmScreenKey.Rewards: Rewards.ApplyPermissions(item); break;
                case E_HrmScreenKey.ContractsAssetsTraining: ContractsAssetsTraining.ApplyPermissions(item); break;
                case E_HrmScreenKey.Permissions: Permissions.ApplyPermissions(item); break;
                case E_HrmScreenKey.InternalChat: InternalChat.ApplyPermissions(item); break;
            }
        }

        // Thêm mới: Nạp dữ liệu API cho màn hình đang hiển thị trong vùng nội dung.
        private Task LoadActiveScreenAsync(E_HrmScreenKey screen) => screen switch
        {
            E_HrmScreenKey.Dashboard => Dashboard.LoadAsync(),
            E_HrmScreenKey.EmployeeList => EmployeeList.LoadAsync(),
            E_HrmScreenKey.EmployeeDetail => string.IsNullOrWhiteSpace(EmployeeDetail.EmployeeId)
                ? LoadFirstEmployeeDetailAsync()
                : EmployeeDetail.LoadEmployeeAsync(EmployeeDetail.EmployeeId),
            E_HrmScreenKey.EmployeeResume => EmployeeResume.LoadAsync(EmployeeResume.Profile?.IdEmployee),
            E_HrmScreenKey.OrgChart => OrgChart.LoadAsync(),
            E_HrmScreenKey.ShiftSetup => ShiftSetup.LoadAsync(),
            E_HrmScreenKey.ScheduleAttendance => ScheduleAttendance.LoadAsync(),
            E_HrmScreenKey.AttendanceRequests => AttendanceRequests.LoadAsync(),
            // Thêm mới: Tải dữ liệu cho màn hình 03.4 Máy chấm công & Wi-Fi và 03.5 Kiosk & QR chấm công.
            E_HrmScreenKey.AttendanceDevices => AttendanceDevices.LoadAsync(),
            E_HrmScreenKey.AttendanceKioskQr => AttendanceKioskQr.LoadAsync(),
            E_HrmScreenKey.TodoKanban => TodoKanban.LoadAsync(),
            E_HrmScreenKey.PayrollVn => PayrollVn.LoadAsync(),
            E_HrmScreenKey.KpiEvaluation => KpiEvaluation.LoadAsync(),
            E_HrmScreenKey.Violations => Violations.LoadAsync(),
            E_HrmScreenKey.Rewards => Rewards.LoadAsync(),
            E_HrmScreenKey.ContractsAssetsTraining => ContractsAssetsTraining.LoadAsync(),
            E_HrmScreenKey.Permissions => Permissions.LoadAsync(),
            E_HrmScreenKey.InternalChat => InternalChat.LoadAsync(),
            _ => Task.CompletedTask
        };

        private async Task LoadFirstEmployeeDetailAsync()
        {
            try
            {
                var list = await _apiClient.GetEmployeesAsync();
                if (list.Count > 0) await EmployeeDetail.LoadEmployeeAsync(list[0].IdEmployee);
                else await EmployeeDetail.LoadForCreateAsync();
            }
            catch { await EmployeeDetail.LoadForCreateAsync(); }
        }

        private async Task NavigateToScreenAsync(E_HrmScreenKey screen)
        {
            ActiveScreen = screen;
            await LoadActiveScreenAsync(screen);
        }

        // Sửa: Mở hộp thoại Dialog 02.2 chế độ thêm mới nhân sự, kế thừa quyền từ mục menu 02.1 Danh sách nhân sự.
        private async Task OpenEmployeeCreateDialogAsync()
        {
            In_SidebarNavItem? empMenu = SidebarSections.SelectMany(s => s.Items)
                .FirstOrDefault(i => HrmMenuTreeHelper.ResolveScreenKey(i) == E_HrmScreenKey.EmployeeList);
            EmployeeDetail.ApplyPermissions(empMenu);
            _dialogService.ShowEmployeeDetail(EmployeeDetail);
            await EmployeeDetail.LoadForCreateAsync();
        }

        // Sửa: Mở hộp thoại Dialog 02.2 nạp sẵn thông tin nhân sự đã chọn (công ty con tự chuyển chế độ chỉ xem).
        private async Task OpenEmployeeDetailDialogAsync(string employeeId)
        {
            In_SidebarNavItem? empMenu = SidebarSections.SelectMany(s => s.Items)
                .FirstOrDefault(i => HrmMenuTreeHelper.ResolveScreenKey(i) == E_HrmScreenKey.EmployeeList);
            EmployeeDetail.ApplyPermissions(empMenu);
            _dialogService.ShowEmployeeDetail(EmployeeDetail);
            await EmployeeDetail.LoadEmployeeAsync(employeeId);
        }

        // Sửa: Mở hộp thoại Dialog 02.3 Lý lịch trích ngang cho nhân sự đã chọn.
        private async Task OpenEmployeeResumeDialogAsync(string employeeId)
        {
            _dialogService.ShowEmployeeResume(EmployeeResume);
            await EmployeeResume.LoadAsync(employeeId);
        }

        // Thêm mới: Hiển thị lỗi cấp khung chính qua Toast nổi thay cho InfoBar inline.
        private void ShowShellError(string message)
        {
            ShellErrorMessage = message;
            HasShellError = true;
            _toast.Error(message, "Thông báo hệ thống");
        }
    }
}