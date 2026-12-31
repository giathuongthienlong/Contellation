// Thêm mới: Service ma trận phân quyền Menu - API xây dựng cây Menu cho WPF client và kiểm tra quyền Endpoint (A7).
using BLL.Heplers;
using BLL.Interfaces.Authentication;
using BLL.Interfaces.Caching;
using DAL.Interfaces.UM;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace BLL.Authentication
{
    public sealed class MenuAuthorizationService : In_MenuAuthorizationService
    {
        private const string CacheScope = "um:menu-auth";
        private readonly In_MenuAuthorizationRepository _repo;
        private readonly In_CacheService _cache;

        public MenuAuthorizationService(In_MenuAuthorizationRepository repo, In_CacheService cache)
        {
            _repo = repo;
            _cache = cache;
        }

        public Task<List<In_UserMenuTreeNode>> GetMyMenuTreeAsync(HrmJwtPrincipal principal, string? moduleCode = null, CancellationToken ct = default)
        {
            string key = $"{CacheScope}:tree:{principal.UserId}:{principal.ActiveCompanyId}:{moduleCode ?? "ALL"}";
            return _cache.GetOrCreateAsync(key, async () =>
            {
                List<In_UserMenuTreeNode> flat = await _repo
                    .GetUserAllowedMenusFlatAsync(principal.UserId, principal.ActiveCompanyId, moduleCode, ct)
                    .ConfigureAwait(false);
                return BuildMenuTree(flat, principal.AllowedModules, principal.Roles);
            }, TimeSpan.FromSeconds(60));
        }

        /// <summary>Dựng cây Menu phân cấp từ danh sách phẳng, đồng thời lọc thêm lớp bảo vệ theo AllowedModules của JWT.</summary>
        public static List<In_UserMenuTreeNode> BuildMenuTree(
            IEnumerable<In_UserMenuTreeNode> flatNodes,
            IReadOnlyCollection<string> allowedModules,
            IReadOnlyCollection<string> roles)
        {
            bool isSysAdmin = roles.Any(r => string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase));
            var allowedSet = new HashSet<string>(allowedModules ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            var filtered = flatNodes
                .Where(n => isSysAdmin || allowedSet.Contains(n.ModuleCode))
                .OrderBy(n => n.SortOrder)
                .ThenBy(n => n.MenuCode, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (In_UserMenuTreeNode n in filtered) n.Children = new List<In_UserMenuTreeNode>();

            var map = filtered.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);
            var roots = new List<In_UserMenuTreeNode>();
            foreach (In_UserMenuTreeNode node in filtered)
            {
                if (!string.IsNullOrWhiteSpace(node.ParentMenuId) && map.TryGetValue(node.ParentMenuId, out In_UserMenuTreeNode? parent))
                    parent.Children.Add(node);
                else
                    roots.Add(node);
            }
            return roots;
        }

        public Task<In_EndpointAccessCheck> CheckEndpointAccessAsync(HrmJwtPrincipal principal, string httpMethod, string routeTemplate, CancellationToken ct = default)
        {
            if (principal.Roles.Any(r => string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase)))
                return Task.FromResult<In_EndpointAccessCheck>(new En_EndpointAccessCheck { IsAllowed = true, Reason = "SYS_ADMIN" });

            string key = $"{CacheScope}:ep:{principal.UserId}:{principal.ActiveCompanyId}:{httpMethod.ToUpperInvariant()}:{routeTemplate.ToLowerInvariant()}";
            return _cache.GetOrCreateAsync(
                key,
                () => _repo.CheckUserEndpointAccessAsync(principal.UserId, httpMethod.ToUpperInvariant(), routeTemplate, principal.ActiveCompanyId, ct),
                TimeSpan.FromSeconds(30));
        }

        public Task<List<In_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default)
            => _repo.GetAllMenusAsync(moduleId, ct);

        public async Task<int> CreateMenuAsync(HrmJwtPrincipal principal, In_AppMenu menu, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(menu);
            menu.CreateTime = DateTime.Now;
            menu.UpdateBy = principal.EmployeeId ?? principal.Username;
            int rows = await _repo.CreateMenuAsync(menu, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return rows;
        }

        public Task<List<In_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default)
            => _repo.GetAllEndpointsAsync(moduleId, ct);

        public async Task<int> CreateEndpointAsync(HrmJwtPrincipal principal, In_AppApiEndpoint endpoint, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(endpoint);
            endpoint.CreateTime = DateTime.Now;
            endpoint.UpdateBy = principal.EmployeeId ?? principal.Username;
            int rows = await _repo.CreateEndpointAsync(endpoint, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return rows;
        }

        public async Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping mapping, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(mapping);
            mapping.CreateTime = DateTime.Now;
            int id = await _repo.CreateMenuApiMappingAsync(mapping, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return id;
        }

        public async Task<int> GrantRoleMenuAccessAsync(HrmJwtPrincipal principal, In_RoleMenuAccess grant, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(grant);
            grant.CreateTime = DateTime.Now;
            grant.UpdateBy = principal.EmployeeId ?? principal.Username;
            int id = await _repo.GrantRoleMenuAccessAsync(grant, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return id;
        }

        // Thêm mới: Đọc danh sách vai trò RBAC phục vụ màn hình 06.1 Phân quyền.
        public Task<List<In_RoleInfo>> GetAllRolesAsync(CancellationToken ct = default)
            => _repo.GetAllRolesAsync(ct);

        // Thêm mới: Đọc danh sách ánh xạ Menu - API phục vụ màn hình 06.1 Phân quyền.
        public Task<List<In_MenuApiMapping>> GetMenuApiMappingsAsync(string? menuId = null, CancellationToken ct = default)
            => _repo.GetMenuApiMappingsAsync(menuId, ct);

        // Thêm mới: Đọc danh sách quyền Menu theo vai trò phục vụ màn hình 06.1 Phân quyền.
        public Task<List<In_RoleMenuAccess>> GetRoleMenuAccessAsync(string? roleId = null, string? menuId = null, CancellationToken ct = default)
            => _repo.GetRoleMenuAccessAsync(roleId, menuId, ct);
    }
}
