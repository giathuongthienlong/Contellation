// Thêm mới: Controller quản lý số dư phép năm nhân sự (A5).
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
    [Route("api/hrm/leave-balances")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    [ContellationEndpointAuthorize]
    public sealed class LeaveBalancesController : ControllerBase
    {
        private readonly In_EmployeeLeaveBalanceService _service;

        public LeaveBalancesController(In_EmployeeLeaveBalanceService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetBalances([FromQuery] string? employeeId, [FromQuery] int? year, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeLeaveBalance.IdEmployee)] = employeeId.Trim();
            if (year.HasValue) filter.Equals[nameof(En_EmployeeLeaveBalance.LeaveYear)] = year.Value;
            var res = await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateBalance([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeLeaveBalance payload = ApiRequestMapper.MapAndValidate<In_EmployeeLeaveBalance, En_EmployeeLeaveBalance>(request);
            payload.RemainingDays = payload.EntitlementDays + payload.CarriedOverDays - payload.UsedDays;
            int id = await _service.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Khởi tạo số dư phép năm thành công."));
        }
    }
}
