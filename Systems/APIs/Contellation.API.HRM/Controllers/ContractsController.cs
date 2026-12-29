// Thêm mới: Controller quản lý Hợp đồng lao động và cảnh báo gia hạn (module HRM, đa công ty).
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
    [Route("api/hrm/contracts")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class ContractsController : ControllerBase
    {
        private readonly In_EmploymentContractService _service;

        public ContractsController(In_EmploymentContractService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetList([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_EmploymentContract.EndDate) };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmploymentContract.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> Create([FromBody] object request, CancellationToken ct)
        {
            In_EmploymentContract payload = ApiRequestMapper.MapAndValidate<In_EmploymentContract, En_EmploymentContract>(request);
            int id = await _service.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Tạo hợp đồng lao động thành công."));
        }

        [HttpPut]
        public async Task<ActionResult<In_ApiResponse<object>>> Update([FromBody] object request, CancellationToken ct)
        {
            In_EmploymentContract payload = ApiRequestMapper.MapAndValidate<In_EmploymentContract, En_EmploymentContract>(request);
            await _service.UpdateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Cập nhật hợp đồng thành công."));
        }
    }
}
