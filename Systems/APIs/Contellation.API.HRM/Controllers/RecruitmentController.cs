// Thêm mới: Controller Tuyển dụng cơ bản (tin tuyển dụng & ứng viên, module HRM, đa công ty).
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
    [Route("api/hrm/recruitment")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class RecruitmentController : ControllerBase
    {
        private readonly In_JobPostingService _jobService;
        private readonly In_CandidateApplicationService _candidateService;

        public RecruitmentController(In_JobPostingService jobService, In_CandidateApplicationService candidateService)
        {
            _jobService = jobService;
            _candidateService = candidateService;
        }

        [HttpGet("jobs")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetJobs([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _jobService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct)));

        [HttpPost("jobs")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateJob([FromBody] object request, CancellationToken ct)
        {
            In_JobPosting payload = ApiRequestMapper.MapAndValidate<In_JobPosting, En_JobPosting>(request);
            await _jobService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo tin tuyển dụng thành công."));
        }

        [HttpPost("candidates")]
        public async Task<ActionResult<In_ApiResponse<object>>> AddCandidate([FromBody] object request, CancellationToken ct)
        {
            In_CandidateApplication payload = ApiRequestMapper.MapAndValidate<In_CandidateApplication, En_CandidateApplication>(request);
            int id = await _candidateService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Thêm hồ sơ ứng viên thành công."));
        }
    }
}
