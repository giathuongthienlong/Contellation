// Thêm mới: Controller ma trận phân quyền Menu - API trả cây Menu hiệu lực cho WPF client và quản trị ánh xạ Menu/Endpoint/Role (A7).
using BLL.Interfaces.Authentication;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.Authentication;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.Configs;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [Route("api/hrm/menus")]
    [HrmAuthorize]
    public sealed class MenusController : ControllerBase
    {
        private readonly In_MenuAuthorizationService _service;

        public MenusController(In_MenuAuthorizationService service)
        {
            _service = service;
        }

        /// <summary>Trả cây Menu mà người dùng hiện tại được phép thấy (lọc theo Module và Vai trò) cho WPF client.</summary>
        [HttpGet("my")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMyMenus([FromQuery] string? moduleCode = null, CancellationToken ct = default)
        {
            var tree = await _service.GetMyMenuTreeAsync(HttpContext.GetHrmPrincipal()!, moduleCode, ct);
            return Ok(ResponseExtention<object>.Ok(tree));
        }

        [HttpGet]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAllMenus([FromQuery] string? moduleId = null, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetAllMenusAsync(moduleId, ct)));

        [HttpPost]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateMenu([FromBody] object request, CancellationToken ct)
        {
            In_AppMenu payload = ApiRequestMapper.MapAndValidate<In_AppMenu, En_AppMenu>(request);
            await _service.CreateMenuAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo Menu thành công."));
        }

        [HttpGet("endpoints")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAllEndpoints([FromQuery] string? moduleId = null, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetAllEndpointsAsync(moduleId, ct)));

        [HttpPost("endpoints")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateEndpoint([FromBody] object request, CancellationToken ct)
        {
            In_AppApiEndpoint payload = ApiRequestMapper.MapAndValidate<In_AppApiEndpoint, En_AppApiEndpoint>(request);
            await _service.CreateEndpointAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Khai báo API Endpoint thành công."));
        }

        [HttpPost("mappings")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateMapping([FromBody] object request, CancellationToken ct)
        {
            In_MenuApiMapping payload = ApiRequestMapper.MapAndValidate<In_MenuApiMapping, En_MenuApiMapping>(request);
            int id = await _service.CreateMenuApiMappingAsync(payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Ánh xạ Menu - API thành công."));
        }

        [HttpPost("role-grants")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GrantRoleMenu([FromBody] object request, CancellationToken ct)
        {
            In_RoleMenuAccess payload = ApiRequestMapper.MapAndValidate<In_RoleMenuAccess, En_RoleMenuAccess>(request);
            int id = await _service.GrantRoleMenuAccessAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Cấp quyền Menu cho vai trò thành công."));
        }

        // Thêm mới: Endpoint đọc danh mục vai trò RBAC phục vụ màn hình 06.1 Phân quyền.
        [HttpGet("roles")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAllRoles(CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetAllRolesAsync(ct)));

        // Thêm mới: Endpoint đọc danh sách ánh xạ Menu - API phục vụ màn hình 06.1 Phân quyền.
        [HttpGet("mappings")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMappings([FromQuery] string? menuId = null, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetMenuApiMappingsAsync(menuId, ct)));

        // Thêm mới: Endpoint đọc danh sách quyền Menu theo vai trò phục vụ màn hình 06.1 Phân quyền.
        [HttpGet("role-grants")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRoleGrants([FromQuery] string? roleId = null, [FromQuery] string? menuId = null, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetRoleMenuAccessAsync(roleId, menuId, ct)));
    }
}
