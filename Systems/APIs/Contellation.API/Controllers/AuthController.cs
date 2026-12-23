// Thêm mới: Controller xác thực, phiên đăng nhập, kiểm tra quyền và đồng bộ vai trò SQL Server cho [UserManagement].
using BLL.HRM;
using Contellation.API.Middleware;
using DTO.HRM;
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
        public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login([FromBody] LoginRequestDto request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string? ua = Request.Headers.UserAgent.FirstOrDefault();
            LoginResponseDto result = await _authService.LoginAsync(request, ip, ua, ct);
            return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Đăng nhập thành công."));
        }

        [HttpPost("refresh")]
        public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Refresh([FromBody] RefreshTokenRequestDto request, CancellationToken ct)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            LoginResponseDto result = await _authService.RefreshTokenAsync(request, ip, ct);
            return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Làm mới phiên thành công."));
        }

        [HttpPost("logout")]
        public async Task<ActionResult<ApiResponse<object>>> Logout([FromBody] RefreshTokenRequestDto request, CancellationToken ct)
        {
            await _authService.LogoutAsync(request, ct);
            return Ok(ApiResponse<object>.Ok(null, "Đăng xuất thành công."));
        }

        [HttpGet("me/permissions")]
        [HrmAuthorize]
        public async Task<ActionResult<ApiResponse<object>>> GetMyPermissions(CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            var (roles, permissions) = await _authService.GetMyRolesAndPermissionsAsync(principal.UserId, ct);
            return Ok(ApiResponse<object>.Ok(new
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
        public async Task<ActionResult<ApiResponse<Guid>>> CreateUser([FromBody] CreateUserRequestDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            Guid id = await _authService.CreateUserAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ApiResponse<Guid>.Ok(id, "Tạo tài khoản thành công."));
        }

        [HttpPost("sync-sql-role")]
        [HrmAuthorize("UM.Role.SyncSql")]
        public async Task<ActionResult<ApiResponse<object>>> SyncSqlRole([FromBody] UserRoleSyncDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _authService.SyncUserToSqlRoleAsync(request, principal.UserId, ct);
            return Ok(ApiResponse<object>.Ok(null, "Đồng bộ vai trò SQL Server thành công."));
        }
    }
}
