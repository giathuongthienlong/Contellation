// Thêm mới: Controller quản lý Khen thưởng (đa công ty, module HRM, chuẩn object -> MapObjectToClass).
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
    [Route("api/hrm/rewards")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class RewardsController : ControllerBase
    {
        private readonly In_RewardTypeService _typeService;
        private readonly In_EmployeeRewardService _rewardService;

        public RewardsController(In_RewardTypeService typeService, In_EmployeeRewardService rewardService)
        {
            _typeService = typeService;
            _rewardService = rewardService;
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
            In_RewardType payload = ApiRequestMapper.MapAndValidate<In_RewardType, En_RewardType>(request);
            await _typeService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo loại khen thưởng thành công."));
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRewards([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_EmployeeReward.RewardDate), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeReward.IdEmployee)] = employeeId.Trim();
            var result = await _rewardService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(result));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateReward([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeReward payload = ApiRequestMapper.MapAndValidate<In_EmployeeReward, En_EmployeeReward>(request);
            int id = await _rewardService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Ghi nhận khen thưởng thành công."));
        }

        [HttpPost("{id:int}/approve")]
        public async Task<ActionResult<In_ApiResponse<object>>> Approve(int id, [FromQuery] bool approve = true, CancellationToken ct = default)
        {
            await _rewardService.ApproveAsync(HttpContext.GetHrmPrincipal()!, id, approve, ct);
            return Ok(ResponseExtention<object>.Ok(null, approve ? "Đã duyệt khen thưởng." : "Đã từ chối khen thưởng."));
        }
    }
}
