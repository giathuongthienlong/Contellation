// Thêm mới: Giao diện ViewModel màn hình 06.1 Phân quyền (Vai trò RBAC, Quyền Menu theo Vai trò, Ánh xạ Menu-API, Danh mục Menu & Endpoint).
using DTO.Authentication;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 06.1 Phân quyền.</summary>
    public interface In_PermissionsViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        string ActiveCompanyId { get; }

        int TotalRoles { get; }
        int TotalMenus { get; }
        int TotalEndpoints { get; }
        int TotalMappings { get; }

        ObservableCollection<En_RoleInfo> Roles { get; }
        ObservableCollection<En_AppMenu> Menus { get; }
        ObservableCollection<En_AppApiEndpoint> Endpoints { get; }
        ObservableCollection<En_MenuApiMapping> Mappings { get; }
        ObservableCollection<En_RoleMenuAccess> RoleGrants { get; }
        ObservableCollection<string> AccessActionOptions { get; }
        ObservableCollection<string> HttpMethodOptions { get; }

        // Dialog cấp quyền Menu cho Vai trò
        En_RoleInfo? GrantRole { get; set; }
        En_AppMenu? GrantMenu { get; set; }
        bool GrantCanView { get; set; }
        bool GrantCanCreate { get; set; }
        bool GrantCanUpdate { get; set; }
        bool GrantCanDelete { get; set; }
        bool GrantCanApprove { get; set; }

        // Dialog ánh xạ Menu - API
        En_AppMenu? MapMenu { get; set; }
        En_AppApiEndpoint? MapEndpoint { get; set; }
        string MapAccessAction { get; set; }

        // Dialog tạo Menu / tạo API Endpoint
        string NewMenuId { get; set; }
        string NewMenuCode { get; set; }
        string NewMenuName { get; set; }
        string NewMenuRoute { get; set; }
        string NewEndpointId { get; set; }
        string NewEndpointMethod { get; set; }
        string NewEndpointRoute { get; set; }
        string NewEndpointName { get; set; }

        ICommand RefreshCommand { get; }
        ICommand OpenGrantRoleDialogCommand { get; }
        ICommand GrantRoleMenuCommand { get; }
        ICommand OpenMappingDialogCommand { get; }
        ICommand CreateMappingCommand { get; }
        ICommand OpenCreateMenuDialogCommand { get; }
        ICommand CreateMenuCommand { get; }
        ICommand OpenCreateEndpointDialogCommand { get; }
        ICommand CreateEndpointCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
