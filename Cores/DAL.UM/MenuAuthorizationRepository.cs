// Thêm mới: Repository ma trận phân quyền Menu - API trong [UserManagement] sử dụng 100% In_SqlExecute tự sinh truy vấn và gọi SP (A7).
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DAL.Interfaces.UM;
using DTO.Authentication;
using DTO.Interfaces.Authentication;

namespace DAL.UM
{
    public sealed class MenuAuthorizationRepository : In_MenuAuthorizationRepository
    {
        private readonly In_HrmDbContext _db;

        public MenuAuthorizationRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_UserMenuTreeNode>> GetUserAllowedMenusFlatAsync(Guid userId, string? companyId, string? moduleCode, CancellationToken ct = default)
            => _db.UserManagementDb.ExecuteStoredProcedureAsync<In_UserMenuTreeNode, En_UserMenuTreeNode>(
                "sp_GetUserAllowedMenus",
                new { UserId = userId, CompanyId = companyId, ModuleCode = moduleCode },
                ct: ct);

        public async Task<In_EndpointAccessCheck> CheckUserEndpointAccessAsync(Guid userId, string httpMethod, string routeTemplate, string? companyId, CancellationToken ct = default)
        {
            List<En_EndpointAccessCheck> rows = await _db.UserManagementDb.ExecuteStoredProcedureAsync<En_EndpointAccessCheck>(
                "sp_CheckUserEndpointAccess",
                new { UserId = userId, HttpMethod = httpMethod, RouteTemplate = routeTemplate, CompanyId = companyId },
                ct: ct).ConfigureAwait(false);
            return rows.FirstOrDefault() ?? new En_EndpointAccessCheck { IsAllowed = false, Reason = "NO_RESULT" };
        }

        public Task<List<In_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_AppMenu.SortOrder) };
            if (!string.IsNullOrWhiteSpace(moduleId))
                filter.Equals[nameof(En_AppMenu.ModuleId)] = moduleId.Trim();
            return _db.UserManagementDb.SelectAsync<In_AppMenu, En_AppMenu>(filter, ct);
        }

        public Task<int> CreateMenuAsync(In_AppMenu menu, CancellationToken ct = default)
        {
            En_AppMenu entity = menu is En_AppMenu c ? c : ObjectMapper.MapObjectToClass<En_AppMenu>(menu);
            return _db.UserManagementDb.InsertAsync(entity, ct);
        }

        public Task<List<In_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_AppApiEndpoint.RouteTemplate) };
            if (!string.IsNullOrWhiteSpace(moduleId))
                filter.Equals[nameof(En_AppApiEndpoint.ModuleId)] = moduleId.Trim();
            return _db.UserManagementDb.SelectAsync<In_AppApiEndpoint, En_AppApiEndpoint>(filter, ct);
        }

        public Task<int> CreateEndpointAsync(In_AppApiEndpoint endpoint, CancellationToken ct = default)
        {
            En_AppApiEndpoint entity = endpoint is En_AppApiEndpoint c ? c : ObjectMapper.MapObjectToClass<En_AppApiEndpoint>(endpoint);
            return _db.UserManagementDb.InsertAsync(entity, ct);
        }

        public Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping mapping, CancellationToken ct = default)
        {
            En_MenuApiMapping entity = mapping is En_MenuApiMapping c ? c : ObjectMapper.MapObjectToClass<En_MenuApiMapping>(mapping);
            return _db.UserManagementDb.InsertAndGetIdentityAsync<En_MenuApiMapping, int>(entity, ct);
        }

        public Task<int> GrantRoleMenuAccessAsync(In_RoleMenuAccess grant, CancellationToken ct = default)
        {
            En_RoleMenuAccess entity = grant is En_RoleMenuAccess c ? c : ObjectMapper.MapObjectToClass<En_RoleMenuAccess>(grant);
            return _db.UserManagementDb.InsertAndGetIdentityAsync<En_RoleMenuAccess, int>(entity, ct);
        }
    }
}
