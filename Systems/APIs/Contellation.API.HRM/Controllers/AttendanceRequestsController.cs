// Thêm mới: Controller đơn từ chấm công hợp nhất mở rộng (đi muộn, về sớm, WFH, công tác, xác nhận công, nghỉ luân phiên, nghỉ việc, tạm hoãn) (A2).
using BLL.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using Contellation.General.Interfaces.Server;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Interfaces.HRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.HRM.Controllers
{
    [ApiController]
    [Route("api/hrm/attendance-requests")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    [ContellationEndpointAuthorize]
    public sealed class AttendanceRequestsController : ControllerBase
    {
        private readonly In_AttendanceRequestService _service;

        public AttendanceRequestsController(In_AttendanceRequestService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRequests(
            [FromQuery] string? employeeId,
            [FromQuery] string? requestType,
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_AttendanceRequest.FromDateTime), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_AttendanceRequest.IdEmployee)] = employeeId.Trim();
            if (!string.IsNullOrWhiteSpace(requestType)) filter.Equals[nameof(En_AttendanceRequest.RequestType)] = requestType.Trim();
            if (!string.IsNullOrWhiteSpace(status)) filter.Equals[nameof(En_AttendanceRequest.Status)] = status.Trim();
            var res = await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> Submit([FromBody] object request, CancellationToken ct)
        {
            In_AttendanceRequest payload = ApiRequestMapper.MapAndValidate<In_AttendanceRequest, En_AttendanceRequest>(request);
            long id = await _service.SubmitRequestAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Gửi đơn từ chấm công thành công."));
        }

        [HttpPost("{id:long}/approve")]
        public async Task<ActionResult<In_ApiResponse<object>>> Approve(long id, [FromQuery] bool approve = true, [FromQuery] string? note = null, CancellationToken ct = default)
        {
            await _service.ApproveRequestAsync(HttpContext.GetHrmPrincipal()!, id, approve, note, ct);
            return Ok(ResponseExtention<object>.Ok(null, approve ? "Đã duyệt đơn từ chấm công." : "Đã từ chối đơn từ chấm công."));
        }
    }
}
