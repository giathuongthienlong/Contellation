// Thay đổi: Áp dụng chuẩn nhận object -> MapObjectToClass trên toàn bộ endpoint, bổ sung API đa công ty và kiểm tra phân hệ (Module).
using BLL.Interfaces;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.Configs;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [Route("api/hrm/auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly In_AuthService _authService;

        public AuthController(In_AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<In_ApiResponse<object>>> Login([FromBody] object request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string? ua = Request.Headers.UserAgent.FirstOrDefault();
            In_Login payload = ApiRequestMapper.MapAndValidate<In_Login, En_Login>(request);
            In_LoginResponse result = await _authService.LoginAsync(payload, ip, ua, ct);
            return Ok(ResponseExtention<object>.Ok(result, "Đăng nhập thành công."));
        }

        [HttpPost("refresh")]
        public async Task<ActionResult<In_ApiResponse<object>>> Refresh([FromBody] object request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            In_RefreshTokenRequest payload = ApiRequestMapper.MapAndValidate<In_RefreshTokenRequest, En_RefreshTokenRequest>(request);
            In_LoginResponse result = await _authService.RefreshTokenAsync(payload, ip, ct);
            return Ok(ResponseExtention<object>.Ok(result, "Làm mới phiên thành công."));
        }

        [HttpPost("logout")]
        public async Task<ActionResult<In_ApiResponse<object>>> Logout([FromBody] object request, CancellationToken ct)
        {
            In_RefreshTokenRequest payload = ApiRequestMapper.MapAndValidate<In_RefreshTokenRequest, En_RefreshTokenRequest>(request);
            await _authService.LogoutAsync(payload, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đăng xuất thành công."));
        }

        [HttpGet("me/companies")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMyCompanies(CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<En_Company> companies = await _authService.GetAccessibleCompaniesAsync(principal.UserId, ct);
            return Ok(ResponseExtention<object>.Ok(new { principal.ActiveCompanyId, Companies = companies }));
        }

        [HttpPost("switch-company")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<object>>> SwitchCompany([FromBody] object request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            In_SwitchCompanyRequest payload = ApiRequestMapper.MapAndValidate<In_SwitchCompanyRequest, En_SwitchCompanyRequest>(request);
            In_LoginResponse result = await _authService.SwitchCompanyAsync(principal, payload, ip, ct);
            return Ok(ResponseExtention<object>.Ok(result, "Chuyển đổi công ty làm việc thành công."));
        }

        [HttpGet("me/modules")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMyModules(CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<En_AppModule> modules = await _authService.GetAllowedModulesAsync(principal.UserId, principal.ActiveCompanyId, ct);
            return Ok(ResponseExtention<object>.Ok(modules));
        }

        [HttpGet("me/permissions")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMyPermissions(CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            var (roles, permissions) = await _authService.GetMyRolesAndPermissionsAsync(principal.UserId, ct);
            return Ok(ResponseExtention<object>.Ok(new
            {
                principal.UserId,
                principal.Username,
                principal.EmployeeId,
                principal.ActiveCompanyId,
                principal.AllowedCompanyIds,
                principal.AllowedModules,
                Roles = roles,
                Permissions = permissions
            }));
        }

        [HttpPost("users")]
        [HrmAuthorize("SYS_USER_MANAGE")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateUser([FromBody] object request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            In_CreateUserRequest payload = ApiRequestMapper.MapAndValidate<In_CreateUserRequest, En_CreateUserRequest>(request);
            Guid userId = await _authService.CreateUserAsync(payload, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(new { UserId = userId }, "Tạo tài khoản thành công."));
        }

        [HttpPost("roles/sync")]
        [HrmAuthorize("SYS_ROLE_SYNC")]
        public async Task<ActionResult<In_ApiResponse<object>>> SyncRole([FromBody] object request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            In_UserRoleSync payload = ApiRequestMapper.MapAndValidate<In_UserRoleSync, En_UserRoleSync>(request);
            await _authService.SyncUserToSqlRoleAsync(payload, principal.UserId, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đồng bộ SQL Server Role thành công."));
        }
    }
}
