// Thêm mới: ViewModel màn hình 06.1 Phân quyền kết nối /api/hrm/menus (Roles, Menus, Endpoints, Mappings, RoleGrants).
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces.Control;
using Contellation.General;
using DTO.Authentication;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>ViewModel điều phối màn hình 06.1 Phân quyền Menu - API.</summary>
    public sealed class PermissionsViewModel : OnChanged, In_PermissionsViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canCreate = true;

        private En_RoleInfo? _grantRole;
        private En_AppMenu? _grantMenu;
        private bool _grantCanView = true;
        private bool _grantCanCreate;
        private bool _grantCanUpdate;
        private bool _grantCanDelete;
        private bool _grantCanApprove;

        private En_AppMenu? _mapMenu;
        private En_AppApiEndpoint? _mapEndpoint;
        private string _mapAccessAction = "Read";

        private string _newMenuId = string.Empty;
        private string _newMenuCode = string.Empty;
        private string _newMenuName = string.Empty;
        private string _newMenuRoute = "/hrm/";
        private string _newEndpointId = string.Empty;
        private string _newEndpointMethod = "GET";
        private string _newEndpointRoute = "/api/hrm/";
        private string _newEndpointName = string.Empty;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public int TotalRoles => Roles.Count;
        public int TotalMenus => Menus.Count;
        public int TotalEndpoints => Endpoints.Count;
        public int TotalMappings => Mappings.Count;

        public ObservableCollection<En_RoleInfo> Roles { get; } = new();
        public ObservableCollection<En_AppMenu> Menus { get; } = new();
        public ObservableCollection<En_AppApiEndpoint> Endpoints { get; } = new();
        public ObservableCollection<En_MenuApiMapping> Mappings { get; } = new();
        public ObservableCollection<En_RoleMenuAccess> RoleGrants { get; } = new();
        public ObservableCollection<string> AccessActionOptions { get; } = new() { "Read", "Create", "Update", "Delete", "Approve" };
        public ObservableCollection<string> HttpMethodOptions { get; } = new() { "GET", "POST", "PUT", "DELETE" };

        public En_RoleInfo? GrantRole { get => _grantRole; set => SetProperty(ref _grantRole, value); }
        public En_AppMenu? GrantMenu { get => _grantMenu; set => SetProperty(ref _grantMenu, value); }
        public bool GrantCanView { get => _grantCanView; set => SetProperty(ref _grantCanView, value); }
        public bool GrantCanCreate { get => _grantCanCreate; set => SetProperty(ref _grantCanCreate, value); }
        public bool GrantCanUpdate { get => _grantCanUpdate; set => SetProperty(ref _grantCanUpdate, value); }
        public bool GrantCanDelete { get => _grantCanDelete; set => SetProperty(ref _grantCanDelete, value); }
        public bool GrantCanApprove { get => _grantCanApprove; set => SetProperty(ref _grantCanApprove, value); }

        public En_AppMenu? MapMenu { get => _mapMenu; set => SetProperty(ref _mapMenu, value); }
        public En_AppApiEndpoint? MapEndpoint { get => _mapEndpoint; set => SetProperty(ref _mapEndpoint, value); }
        public string MapAccessAction { get => _mapAccessAction; set => SetProperty(ref _mapAccessAction, value); }

        public string NewMenuId { get => _newMenuId; set => SetProperty(ref _newMenuId, value); }
        public string NewMenuCode { get => _newMenuCode; set => SetProperty(ref _newMenuCode, value); }
        public string NewMenuName { get => _newMenuName; set => SetProperty(ref _newMenuName, value); }
        public string NewMenuRoute { get => _newMenuRoute; set => SetProperty(ref _newMenuRoute, value); }
        public string NewEndpointId { get => _newEndpointId; set => SetProperty(ref _newEndpointId, value); }
        public string NewEndpointMethod { get => _newEndpointMethod; set => SetProperty(ref _newEndpointMethod, value); }
        public string NewEndpointRoute { get => _newEndpointRoute; set => SetProperty(ref _newEndpointRoute, value); }
        public string NewEndpointName { get => _newEndpointName; set => SetProperty(ref _newEndpointName, value); }

        public ICommand RefreshCommand { get; }
        public ICommand OpenGrantRoleDialogCommand { get; }
        public ICommand GrantRoleMenuCommand { get; }
        public ICommand OpenMappingDialogCommand { get; }
        public ICommand CreateMappingCommand { get; }
        public ICommand OpenCreateMenuDialogCommand { get; }
        public ICommand CreateMenuCommand { get; }
        public ICommand OpenCreateEndpointDialogCommand { get; }
        public ICommand CreateEndpointCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public PermissionsViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmDialogService dialog, In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenGrantRoleDialogCommand = new RelayCommand<object>(_ => { GrantRole = Roles.FirstOrDefault(); GrantMenu = Menus.FirstOrDefault(); GrantCanView = true; _dialog.ShowDialog(this, "PermissionGrantDialogTemplate", 560, 460); });
            GrantRoleMenuCommand = new RelayCommand<object>(async _ => await GrantRoleMenuAsync());
            OpenMappingDialogCommand = new RelayCommand<object>(_ => { MapMenu = Menus.FirstOrDefault(); MapEndpoint = Endpoints.FirstOrDefault(); MapAccessAction = "Read"; _dialog.ShowDialog(this, "PermissionMappingDialogTemplate", 560, 420); });
            CreateMappingCommand = new RelayCommand<object>(async _ => await CreateMappingAsync());
            OpenCreateMenuDialogCommand = new RelayCommand<object>(_ => { NewMenuId = $"MENU_HRM_{DateTime.Now:HHmm}"; NewMenuCode = $"HRM_CUSTOM_{DateTime.Now:HHmm}"; NewMenuName = string.Empty; NewMenuRoute = "/hrm/custom"; _dialog.ShowDialog(this, "PermissionMenuCreateDialogTemplate", 560, 440); });
            CreateMenuCommand = new RelayCommand<object>(async _ => await CreateMenuAsync());
            OpenCreateEndpointDialogCommand = new RelayCommand<object>(_ => { NewEndpointId = $"EP_HRM_{DateTime.Now:HHmm}"; NewEndpointMethod = "GET"; NewEndpointRoute = "/api/hrm/"; NewEndpointName = string.Empty; _dialog.ShowDialog(this, "PermissionEndpointCreateDialogTemplate", 560, 460); });
            CreateEndpointCommand = new RelayCommand<object>(async _ => await CreateEndpointAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem) => CanCreate = menuItem?.CanCreate ?? true;

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                var rolT = _apiClient.GetAllRolesAsync(ct);
                var menT = _apiClient.GetAllMenusAsync(null, ct);
                var epT = _apiClient.GetAllEndpointsAsync(null, ct);
                var mapT = _apiClient.GetMenuApiMappingsAsync(null, ct);
                var grT = _apiClient.GetRoleMenuGrantsAsync(null, null, ct);
                await Task.WhenAll(rolT, menT, epT, mapT, grT);

                Roles.Clear(); foreach (var r in rolT.Result) Roles.Add(r);
                Menus.Clear(); foreach (var m in menT.Result) Menus.Add(m);
                Endpoints.Clear(); foreach (var e in epT.Result) Endpoints.Add(e);
                Mappings.Clear(); foreach (var x in mapT.Result) Mappings.Add(x);
                RoleGrants.Clear(); foreach (var g in grT.Result) RoleGrants.Add(g);
                OnPropertyChanged(nameof(TotalRoles));
                OnPropertyChanged(nameof(TotalMenus));
                OnPropertyChanged(nameof(TotalEndpoints));
                OnPropertyChanged(nameof(TotalMappings));
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.1 Phân quyền"); }
            finally { IsLoading = false; }
        }

        private async Task GrantRoleMenuAsync()
        {
            if (GrantRole is null || GrantMenu is null) { _toast.Warning("Chọn vai trò và Menu.", "06.1 Phân quyền"); return; }
            try
            {
                await _apiClient.GrantRoleMenuAsync(new En_RoleMenuAccess
                {
                    RoleId = GrantRole.RoleId,
                    MenuId = GrantMenu.Id,
                    CompanyId = ActiveCompanyId,
                    CanView = GrantCanView,
                    CanCreate = GrantCanCreate,
                    CanUpdate = GrantCanUpdate,
                    CanDelete = GrantCanDelete,
                    CanApprove = GrantCanApprove
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã cấp quyền Menu cho vai trò.", "06.1 Phân quyền");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.1 Phân quyền"); }
        }

        private async Task CreateMappingAsync()
        {
            if (MapMenu is null || MapEndpoint is null) { _toast.Warning("Chọn Menu và API Endpoint.", "06.1 Phân quyền"); return; }
            try
            {
                await _apiClient.CreateMenuApiMappingAsync(new En_MenuApiMapping
                {
                    MenuId = MapMenu.Id,
                    EndpointId = MapEndpoint.Id,
                    AccessAction = MapAccessAction
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo ánh xạ Menu - API.", "06.1 Phân quyền");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.1 Phân quyền"); }
        }

        private async Task CreateMenuAsync()
        {
            if (string.IsNullOrWhiteSpace(NewMenuId) || string.IsNullOrWhiteSpace(NewMenuName)) { _toast.Warning("Nhập mã và tên Menu.", "06.1 Phân quyền"); return; }
            try
            {
                await _apiClient.CreateMenuAsync(new En_AppMenu
                {
                    Id = NewMenuId.Trim().ToUpperInvariant(),
                    ModuleId = "MOD_HRM",
                    ParentMenuId = "MENU_HRM_ROOT",
                    MenuCode = NewMenuCode.Trim().ToUpperInvariant(),
                    DisplayName = NewMenuName.Trim(),
                    RoutePath = NewMenuRoute?.Trim(),
                    IconKey = "Lock",
                    SortOrder = 90,
                    IsVisible = true,
                    IsActive = true
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo Menu mới.", "06.1 Phân quyền");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.1 Phân quyền"); }
        }

        private async Task CreateEndpointAsync()
        {
            if (string.IsNullOrWhiteSpace(NewEndpointId) || string.IsNullOrWhiteSpace(NewEndpointRoute) || string.IsNullOrWhiteSpace(NewEndpointName))
            {
                _toast.Warning("Nhập đủ mã, đường dẫn và tên API Endpoint.", "06.1 Phân quyền");
                return;
            }
            try
            {
                await _apiClient.CreateEndpointAsync(new En_AppApiEndpoint
                {
                    Id = NewEndpointId.Trim().ToUpperInvariant(),
                    ModuleId = "MOD_HRM",
                    HttpMethod = NewEndpointMethod,
                    RouteTemplate = NewEndpointRoute.Trim(),
                    DisplayName = NewEndpointName.Trim(),
                    IsActive = true
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã khai báo API Endpoint.", "06.1 Phân quyền");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "06.1 Phân quyền"); }
        }
    }
}
