// Thêm mới: Controller bằng chứng vi phạm & quy trình khiếu nại vi phạm (nộp -> xem xét -> giải quyết) (A1).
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
    [ContellationEndpointAuthorize]
    public sealed class ViolationAppealsController : ControllerBase
    {
        private readonly In_EmployeeViolationEvidenceService _evidenceService;
        private readonly In_EmployeeViolationAppealService _appealService;

        public ViolationAppealsController(
            In_EmployeeViolationEvidenceService evidenceService,
            In_EmployeeViolationAppealService appealService)
        {
            _evidenceService = evidenceService;
            _appealService = appealService;
        }

        [HttpGet("{violationId:int}/evidences")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetEvidences(int violationId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            filter.Equals[nameof(En_EmployeeViolationEvidence.ViolationId)] = violationId;
            var res = await _evidenceService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost("{violationId:int}/evidences")]
        public async Task<ActionResult<In_ApiResponse<object>>> AddEvidence(int violationId, [FromBody] object request, CancellationToken ct)
        {
            In_EmployeeViolationEvidence payload = ApiRequestMapper.MapAndValidate<In_EmployeeViolationEvidence, En_EmployeeViolationEvidence>(request);
            payload.ViolationId = violationId;
            int id = await _evidenceService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Đính kèm bằng chứng vi phạm thành công."));
        }

        [HttpGet("appeals")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAppeals([FromQuery] int? violationId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_EmployeeViolationAppeal.Id), OrderDescending = true };
            if (violationId.HasValue) filter.Equals[nameof(En_EmployeeViolationAppeal.ViolationId)] = violationId.Value;
            if (!string.IsNullOrWhiteSpace(status)) filter.Equals[nameof(En_EmployeeViolationAppeal.Status)] = status.Trim();
            var res = await _appealService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost("appeals")]
        public async Task<ActionResult<In_ApiResponse<object>>> SubmitAppeal([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeViolationAppeal payload = ApiRequestMapper.MapAndValidate<In_EmployeeViolationAppeal, En_EmployeeViolationAppeal>(request);
            int id = await _appealService.SubmitAppealAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Gửi khiếu nại vi phạm thành công."));
        }

        [HttpPost("appeals/{appealId:int}/review")]
        public async Task<ActionResult<In_ApiResponse<object>>> StartReview(int appealId, CancellationToken ct)
        {
            await _appealService.StartReviewAsync(HttpContext.GetHrmPrincipal()!, appealId, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã chuyển khiếu nại sang trạng thái đang xem xét."));
        }

        [HttpPost("appeals/{appealId:int}/resolve")]
        public async Task<ActionResult<In_ApiResponse<object>>> ResolveAppeal(int appealId, [FromBody] object request, CancellationToken ct)
        {
            In_ResolveAppealRequest payload = ApiRequestMapper.MapAndValidate<In_ResolveAppealRequest, En_ResolveAppealRequest>(request);
            await _appealService.ResolveAppealAsync(HttpContext.GetHrmPrincipal()!, appealId, payload, ct);
            return Ok(ResponseExtention<object>.Ok(null, payload.Approve ? "Đã chấp nhận khiếu nại vi phạm." : "Đã từ chối khiếu nại vi phạm."));
        }
    }
}
