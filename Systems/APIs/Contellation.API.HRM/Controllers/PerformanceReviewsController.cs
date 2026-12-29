// Thêm mới: Controller Đánh giá định kỳ (module HRM, đa công ty).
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
    [Route("api/hrm/reviews")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class PerformanceReviewsController : ControllerBase
    {
        private readonly In_PerformanceReviewCycleService _cycleService;
        private readonly In_PerformanceReviewService _reviewService;

        public PerformanceReviewsController(In_PerformanceReviewCycleService cycleService, In_PerformanceReviewService reviewService)
        {
            _cycleService = cycleService;
            _reviewService = reviewService;
        }

        [HttpGet("cycles")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetCycles([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _cycleService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct)));

        [HttpPost("cycles")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateCycle([FromBody] object request, CancellationToken ct)
        {
            In_PerformanceReviewCycle payload = ApiRequestMapper.MapAndValidate<In_PerformanceReviewCycle, En_PerformanceReviewCycle>(request);
            await _cycleService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo kỳ đánh giá thành công."));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateReview([FromBody] object request, CancellationToken ct)
        {
            In_PerformanceReview payload = ApiRequestMapper.MapAndValidate<In_PerformanceReview, En_PerformanceReview>(request);
            int id = await _reviewService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Lưu phiếu đánh giá thành công."));
        }
    }
}
