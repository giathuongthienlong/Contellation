// Thêm mới: Controller Thông báo nội bộ theo công ty (module HRM).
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
    [Route("api/hrm/announcements")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class AnnouncementsController : ControllerBase
    {
        private readonly In_InternalAnnouncementService _service;

        public AnnouncementsController(In_InternalAnnouncementService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetList([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_InternalAnnouncement.PublishedAt), OrderDescending = true };
            return Ok(ResponseExtention<object>.Ok(await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> Publish([FromBody] object request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            In_InternalAnnouncement payload = ApiRequestMapper.MapAndValidate<In_InternalAnnouncement, En_InternalAnnouncement>(request);
            payload.PublishedBy = principal.EmployeeId ?? principal.Username;
            int id = await _service.CreateAndGetIdAsync(principal, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Đăng thông báo nội bộ thành công."));
        }
    }
}
