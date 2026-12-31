// Thay đổi: Áp dụng chuẩn nhận object -> MapObjectToClass trên toàn bộ endpoint, bổ sung API đa công ty và kiểm tra phân hệ (Module).
using BLL.Interfaces;
#if CONTELLATION_CORE_HRM
using BLL.Interfaces.HRM;
using DTO.Interfaces.HRM;
#endif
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
#if CONTELLATION_CORE_HRM
        private readonly In_QrAttendanceService? _qrService;
#endif

        public AuthController(In_AuthService authService
#if CONTELLATION_CORE_HRM
            , In_QrAttendanceService? qrService = null
#endif
        )
        {
            _authService = authService;
#if CONTELLATION_CORE_HRM
            _qrService = qrService;
#endif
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

#if CONTELLATION_CORE_HRM
        // Thêm mới: Tạo phiên QR đăng nhập Desktop (hiệu lực 90 giây, chỉ dùng 1 lần).
        [HttpPost("qr/create")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateLoginQr([FromBody] object? request, CancellationToken ct)
        {
            if (_qrService is null) return NotFound(ResponseExtention<object>.Fail("Dịch vụ QR chưa được kích hoạt."));
            In_QrLoginCreateRequest payload = request is null
                ? new En_QrLoginCreateRequest()
                : ApiRequestMapper.MapAndValidate<In_QrLoginCreateRequest, En_QrLoginCreateRequest>(request);
            object qr = await _qrService.CreateDesktopLoginQrAsync(payload, ct);
            return Ok(ResponseExtention<object>.Ok(qr, "Đã tạo mã QR đăng nhập."));
        }

        // Thêm mới: Desktop hỏi trạng thái phiên QR; khi Mobile đã phê duyệt sẽ trả về JWT + RefreshToken (và tiêu thụ ngay mã QR).
        [HttpGet("qr/{token}/poll")]
        public async Task<ActionResult<In_ApiResponse<object>>> PollLoginQr(string token, CancellationToken ct)
        {
            if (_qrService is null) return NotFound(ResponseExtention<object>.Fail("Dịch vụ QR chưa được kích hoạt."));
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            object status = await _qrService.PollDesktopLoginQrAsync(token, ip, ct);
            return Ok(ResponseExtention<object>.Ok(status));
        }

        // Thêm mới: Ứng dụng Mobile đã đăng nhập quét mã QR trên Desktop và gửi xác nhận đăng nhập.
        [HttpPost("qr/approve")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<object>>> ApproveLoginQr([FromBody] object request, CancellationToken ct)
        {
            if (_qrService is null) return NotFound(ResponseExtention<object>.Fail("Dịch vụ QR chưa được kích hoạt."));
            In_QrApproveRequest payload = ApiRequestMapper.MapAndValidate<In_QrApproveRequest, En_QrApproveRequest>(request);
            await _qrService.ApproveDesktopLoginQrAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xác nhận đăng nhập Desktop thành công."));
        }
#endif
    }
}
