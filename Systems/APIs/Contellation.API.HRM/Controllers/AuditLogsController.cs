// Thêm mới: Controller tra cứu Nhật ký thay đổi (Audit Log) theo phạm vi đa công ty (module HRM).
using BLL.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.Interfaces.Configs;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.HRM.Controllers
{
    [ApiController]
    [Route("api/hrm/audit-logs")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class AuditLogsController : ControllerBase
    {
        private readonly In_HrmAuditLogService _service;

        public AuditLogsController(In_HrmAuditLogService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRecent([FromQuery] string? tableName, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _service.GetRecentAsync(HttpContext.GetHrmPrincipal()!, tableName, page, pageSize, ct)));
    }
}
