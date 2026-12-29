// Thêm mới: Controller xác thực, phiên đăng nhập, kiểm tra quyền và đồng bộ vai trò SQL Server cho [UserManagement].
using BLL.Interfaces;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using Contellation.Genaral.Heplers;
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
        public async Task<ActionResult<In_ApiResponse<In_LoginResponse>>> Login([FromBody] object request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string? ua = Request.Headers.UserAgent.FirstOrDefault();
            In_LoginResponse result = await _authService.LoginAsync(ObjectMapper.MapObjectToClass<In_Login, En_Login>(request), ip, ua, ct);
            return Ok(ResponseExtention<In_LoginResponse>.Ok(result, "Đăng nhập thành công."));
        }

        [HttpPost("refresh")]
        public async Task<ActionResult<In_ApiResponse<In_LoginResponse>>> Refresh([FromBody] RefreshTokenRequestDto request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            In_LoginResponse result = await _authService.RefreshTokenAsync(request, ip, ct);
            return Ok(ResponseExtention<In_LoginResponse>.Ok(result, "Làm mới phiên thành công."));
        }

        [HttpPost("logout")]
        public async Task<ActionResult<In_ApiResponse<object>>> Logout([FromBody] RefreshTokenRequestDto request, CancellationToken ct)
        {
            await _authService.LogoutAsync(request, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đăng xuất thành công."));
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
                Roles = roles,
                Permissions = permissions
            }));
        }

        [HttpPost("users")]
        [HrmAuthorize("UM.User.Manage")]
        public async Task<ActionResult<In_ApiResponse<Guid>>> CreateUser([FromBody] CreateUserRequestDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            Guid id = await _authService.CreateUserAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<Guid>.Ok(id, "Tạo tài khoản thành công."));
        }

        [HttpPost("sync-sql-role")]
        [HrmAuthorize("UM.Role.SyncSql")]
        public async Task<ActionResult<In_ApiResponse<object>>> SyncSqlRole([FromBody] UserRoleSyncDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _authService.SyncUserToSqlRoleAsync(request, principal.UserId, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đồng bộ vai trò SQL Server thành công."));
        }
    }
}
