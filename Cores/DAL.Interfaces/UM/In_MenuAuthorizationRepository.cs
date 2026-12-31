// Thêm mới: Interface DAL ma trận phân quyền Menu - API trong CSDL [UserManagement] (A7).
using DTO.Interfaces.Authentication;

namespace DAL.Interfaces.UM
{
    public interface In_MenuAuthorizationRepository
    {
        Task<List<In_UserMenuTreeNode>> GetUserAllowedMenusFlatAsync(Guid userId, string? companyId, string? moduleCode, CancellationToken ct = default);
        Task<In_EndpointAccessCheck> CheckUserEndpointAccessAsync(Guid userId, string httpMethod, string routeTemplate, string? companyId, CancellationToken ct = default);
        Task<List<In_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default);
        Task<int> CreateMenuAsync(In_AppMenu menu, CancellationToken ct = default);
        Task<List<In_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default);
        Task<int> CreateEndpointAsync(In_AppApiEndpoint endpoint, CancellationToken ct = default);
        Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping mapping, CancellationToken ct = default);
        Task<int> GrantRoleMenuAccessAsync(In_RoleMenuAccess grant, CancellationToken ct = default);
        // Thêm mới: Đọc danh mục vai trò, ánh xạ Menu-API và quyền Menu theo vai trò cho màn hình 06.1 Phân quyền.
        Task<List<In_RoleInfo>> GetAllRolesAsync(CancellationToken ct = default);
        Task<List<In_MenuApiMapping>> GetMenuApiMappingsAsync(string? menuId = null, CancellationToken ct = default);
        Task<List<In_RoleMenuAccess>> GetRoleMenuAccessAsync(string? roleId = null, string? menuId = null, CancellationToken ct = default);
    }
}
