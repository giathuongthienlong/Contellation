// Thêm mới: Controller quản lý kỳ công (mở / khóa / đóng kỳ công) (A3).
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
    [Route("api/hrm/attendance-periods")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    [ContellationEndpointAuthorize]
    public sealed class AttendancePeriodsController : ControllerBase
    {
        private readonly In_AttendancePeriodService _service;

        public AttendancePeriodsController(In_AttendancePeriodService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetPeriods([FromQuery] int? year, [FromQuery] int page = 1, [FromQuery] int pageSize = 24, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_AttendancePeriod.FromDate), OrderDescending = true };
            if (year.HasValue) filter.Equals[nameof(En_AttendancePeriod.PeriodYear)] = year.Value;
            var res = await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreatePeriod([FromBody] object request, CancellationToken ct)
        {
            In_AttendancePeriod payload = ApiRequestMapper.MapAndValidate<In_AttendancePeriod, En_AttendancePeriod>(request);
            await _service.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo kỳ công thành công."));
        }

        [HttpPost("{periodId}/lock")]
        public async Task<ActionResult<In_ApiResponse<object>>> Lock(string periodId, [FromQuery] string? note = null, CancellationToken ct = default)
        {
            await _service.LockPeriodAsync(HttpContext.GetHrmPrincipal()!, periodId, note, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã khóa kỳ công."));
        }

        [HttpPost("{periodId}/unlock")]
        public async Task<ActionResult<In_ApiResponse<object>>> Unlock(string periodId, CancellationToken ct = default)
        {
            await _service.UnlockPeriodAsync(HttpContext.GetHrmPrincipal()!, periodId, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã mở khóa kỳ công."));
        }

        [HttpPost("{periodId}/close")]
        public async Task<ActionResult<In_ApiResponse<object>>> Close(string periodId, [FromQuery] string? note = null, CancellationToken ct = default)
        {
            await _service.ClosePeriodAsync(HttpContext.GetHrmPrincipal()!, periodId, note, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã đóng kỳ công vĩnh viễn."));
        }
    }
}
