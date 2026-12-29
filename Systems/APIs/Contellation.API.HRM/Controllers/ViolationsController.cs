// Thêm mới: Controller quản lý Vi phạm & Kỷ luật (đa công ty, module HRM, chuẩn nhận/gửi object qua ObjectMapper).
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
    [Route("api/hrm/violations")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class ViolationsController : ControllerBase
    {
        private readonly In_ViolationTypeService _typeService;
        private readonly In_EmployeeViolationService _violationService;

        public ViolationsController(In_ViolationTypeService typeService, In_EmployeeViolationService violationService)
        {
            _typeService = typeService;
            _violationService = violationService;
        }

        [HttpGet("types")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetTypes([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            Response.Headers["Cache-Control"] = "private, max-age=60";
            var result = await _typeService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct);
            return Ok(ResponseExtention<object>.Ok(result));
        }

        [HttpPost("types")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateType([FromBody] object request, CancellationToken ct)
        {
            In_ViolationType payload = ApiRequestMapper.MapAndValidate<In_ViolationType, En_ViolationType>(request);
            await _typeService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo loại vi phạm thành công."));
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetViolations([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_EmployeeViolation.ViolationDate), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeViolation.IdEmployee)] = employeeId.Trim();
            var result = await _violationService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(result));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateViolation([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeViolation payload = ApiRequestMapper.MapAndValidate<In_EmployeeViolation, En_EmployeeViolation>(request);
            int id = await _violationService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Ghi nhận vi phạm thành công."));
        }

        [HttpPost("{id:int}/approve")]
        public async Task<ActionResult<In_ApiResponse<object>>> Approve(int id, [FromQuery] bool approve = true, CancellationToken ct = default)
        {
            await _violationService.ApproveAsync(HttpContext.GetHrmPrincipal()!, id, approve, ct);
            return Ok(ResponseExtention<object>.Ok(null, approve ? "Đã duyệt vi phạm." : "Đã từ chối phiếu vi phạm."));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<In_ApiResponse<object>>> Delete(int id, CancellationToken ct)
        {
            await _violationService.DeleteAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xóa mềm bản ghi vi phạm."));
        }
    }
}
