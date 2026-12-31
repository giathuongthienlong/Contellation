// Thêm mới: Controller chấm công QR xoay vòng, Wi-Fi nội bộ, Kiosk Desktop và tổng hợp cá nhân cho Mobile.
using BLL.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Interfaces.HRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.HRM.Controllers
{
    [ApiController]
    [Route("api/hrm")]
    public sealed class MobileAttendanceController : ControllerBase
    {
        private readonly In_QrAttendanceService _service;

        public MobileAttendanceController(In_QrAttendanceService service)
        {
            _service = service;
        }

        // Phát mã QR chấm công xoay vòng cho màn hình Desktop (hết hạn sau 45s, xoay mới sau 30s).
        [HttpPost("attendance-qr/issue")]
        [HrmAuthorize]
        [ContellationModule("HRM")]
        public async Task<ActionResult<In_ApiResponse<object>>> IssueCheckInQr(CancellationToken ct)
        {
            object qr = await _service.IssueCheckInQrAsync(HttpContext.GetHrmPrincipal()!, ct);
            return Ok(ResponseExtention<object>.Ok(qr, "Đã tạo mã QR chấm công."));
        }

        // Chấm công bằng QR, Wi-Fi nội bộ hoặc Kiosk cho tài khoản đã đăng nhập.
        [HttpPost("mobile-attendance/checkin")]
        [HrmAuthorize]
        [ContellationModule("HRM")]
        public async Task<ActionResult<In_ApiResponse<object>>> MobileCheckIn([FromBody] object request, CancellationToken ct)
        {
            In_MobileCheckInRequest payload = ApiRequestMapper.MapAndValidate<In_MobileCheckInRequest, En_MobileCheckInRequest>(request);
            string? ip = ResolveClientIp();
            object result = await _service.RecordMobileOrKioskPunchAsync(HttpContext.GetHrmPrincipal()!, payload, ip, ct);
            return Ok(ResponseExtention<object>.Ok(result, "Ghi nhận chấm công thành công."));
        }

        // Đăng nhập nhanh để chấm công trực tiếp trên màn hình Kiosk Desktop (không đổi phiên đăng nhập hiện tại).
        [HttpPost("mobile-attendance/kiosk-punch")]
        public async Task<ActionResult<In_ApiResponse<object>>> KioskLoginPunch([FromBody] object request, CancellationToken ct)
        {
            In_KioskPunchRequest payload = ApiRequestMapper.MapAndValidate<In_KioskPunchRequest, En_KioskPunchRequest>(request);
            string? ip = ResolveClientIp();
            string? ua = Request.Headers.UserAgent.FirstOrDefault();
            object result = await _service.RecordKioskLoginPunchAsync(payload, ip, ua, ct);
            return Ok(ResponseExtention<object>.Ok(result, "Chấm công Kiosk thành công."));
        }

        // Tổng hợp thông tin cá nhân, số ngày phép năm còn lại, số ngày công đã chấm trong tháng cho Mobile.
        [HttpGet("mobile-attendance/summary")]
        [HrmAuthorize]
        [ContellationModule("HRM")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetMobileSummary(CancellationToken ct)
        {
            In_MobileAttendanceSummary summary = await _service.GetMobileSummaryAsync(HttpContext.GetHrmPrincipal()!, ct);
            return Ok(ResponseExtention<object>.Ok(summary));
        }

        private string? ResolveClientIp()
        {
            string? xff = Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(xff))
                return xff.Split(',')[0].Trim();
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }
    }
}
