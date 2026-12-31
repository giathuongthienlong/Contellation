// Thêm mới: Interface BLL ma trận phân quyền Menu - API trả cây Menu cho WPF client và kiểm tra quyền mức Endpoint (A7).
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace BLL.Interfaces.Authentication
{
    public interface In_MenuAuthorizationService
    {
        Task<List<In_UserMenuTreeNode>> GetMyMenuTreeAsync(HrmJwtPrincipal principal, string? moduleCode = null, CancellationToken ct = default);
        Task<In_EndpointAccessCheck> CheckEndpointAccessAsync(HrmJwtPrincipal principal, string httpMethod, string routeTemplate, CancellationToken ct = default);
        Task<List<In_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default);
        Task<int> CreateMenuAsync(HrmJwtPrincipal principal, In_AppMenu menu, CancellationToken ct = default);
        Task<List<In_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default);
        Task<int> CreateEndpointAsync(HrmJwtPrincipal principal, In_AppApiEndpoint endpoint, CancellationToken ct = default);
        Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping mapping, CancellationToken ct = default);
        Task<int> GrantRoleMenuAccessAsync(HrmJwtPrincipal principal, In_RoleMenuAccess grant, CancellationToken ct = default);
        // Thêm mới: Đọc danh mục vai trò, ánh xạ Menu-API và quyền Menu theo vai trò cho màn hình 06.1 Phân quyền.
        Task<List<In_RoleInfo>> GetAllRolesAsync(CancellationToken ct = default);
        Task<List<In_MenuApiMapping>> GetMenuApiMappingsAsync(string? menuId = null, CancellationToken ct = default);
        Task<List<In_RoleMenuAccess>> GetRoleMenuAccessAsync(string? roleId = null, string? menuId = null, CancellationToken ct = default);
    }
}
