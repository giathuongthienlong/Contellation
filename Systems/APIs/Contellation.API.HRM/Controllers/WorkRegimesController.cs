// Thêm mới: Controller chế độ công theo công ty & gán chế độ công nhân sự (A4).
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
    [Route("api/hrm/work-regimes")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    [ContellationEndpointAuthorize]
    public sealed class WorkRegimesController : ControllerBase
    {
        private readonly In_WorkRegimeService _regimeService;
        private readonly In_EmployeeWorkRegimeService _empRegimeService;

        public WorkRegimesController(In_WorkRegimeService regimeService, In_EmployeeWorkRegimeService empRegimeService)
        {
            _regimeService = regimeService;
            _empRegimeService = empRegimeService;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRegimes([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var res = await _regimeService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateRegime([FromBody] object request, CancellationToken ct)
        {
            In_WorkRegime payload = ApiRequestMapper.MapAndValidate<In_WorkRegime, En_WorkRegime>(request);
            await _regimeService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo chế độ công thành công."));
        }

        [HttpGet("assignments")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAssignments([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeWorkRegime.IdEmployee)] = employeeId.Trim();
            var res = await _empRegimeService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost("assignments")]
        public async Task<ActionResult<In_ApiResponse<object>>> AssignEmployee([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeWorkRegime payload = ApiRequestMapper.MapAndValidate<In_EmployeeWorkRegime, En_EmployeeWorkRegime>(request);
            int id = await _empRegimeService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Gán chế độ công cho nhân viên thành công."));
        }
    }
}
