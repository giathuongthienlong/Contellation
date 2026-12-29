using Contellation.API.Authentication.Attribute;
// Thêm mới: Controller tính KPI tạm tính theo To-do Task và tính lương chuẩn Việt Nam (BHXH/BHYT/BHTN/Thuế TNCN 7 bậc).
using BLL.HRM;
using BLL.Interfaces;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Response;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [ContellationModule("HRM")]
    [Route("api/hrm")]
    public sealed class PayrollKpiController : ControllerBase
    {
        private readonly In_PayrollKpiService _service;

        public PayrollKpiController(In_PayrollKpiService service)
        {
            _service = service;
        }

        [HttpGet("periods")]
        [HrmAuthorize("HRM.KPI.Read")]
        public async Task<ActionResult<In_ApiResponse<List<PayrollPeriodDto>>>> GetPeriods(CancellationToken ct)
            => Ok(ResponseExtention<List<PayrollPeriodDto>>.Ok(await _service.GetPeriodsAsync(ct)));

        [HttpPost("periods")]
        [HrmAuthorize("HRM.Payroll.Calculate")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreatePeriod([FromBody] object requestObj, CancellationToken ct)
        {
            PayrollPeriodDto request = ApiRequestMapper.MapAndValidate<PayrollPeriodDto, PayrollPeriodDto>(requestObj);
            await _service.CreatePeriodAsync(request, ct);
            return Ok(ResponseExtention<object>.Ok(new { request.PeriodId }, "Tạo kỳ lương thành công."));
        }

        [HttpPost("kpi/calculate")]
        [HrmAuthorize("HRM.KPI.Calculate")]
        public async Task<ActionResult<In_ApiResponse<List<EmployeeKpiDetailDto>>>> CalculateKpi([FromBody] object requestObj, CancellationToken ct)
        {
            CalculateKpiRequestDto request = ApiRequestMapper.MapAndValidate<CalculateKpiRequestDto, CalculateKpiRequestDto>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<EmployeeKpiDetailDto> data = await _service.CalculateKpiAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<List<EmployeeKpiDetailDto>>.Ok(data, "Tính KPI từ To-do Task thành công."));
        }

        [HttpGet("kpi")]
        [HrmAuthorize("HRM.KPI.Read")]
        public async Task<ActionResult<In_ApiResponse<List<EmployeeKpiDetailDto>>>> GetKpi(
            [FromQuery] string periodId, [FromQuery] string? employeeId, CancellationToken ct)
            => Ok(ResponseExtention<List<EmployeeKpiDetailDto>>.Ok(await _service.GetKpiDetailsAsync(periodId, employeeId, ct)));

        [HttpPost("payroll/calculate")]
        [HrmAuthorize("HRM.Payroll.Calculate")]
        public async Task<ActionResult<In_ApiResponse<List<PayrollSummaryDto>>>> CalculatePayroll([FromBody] object requestObj, CancellationToken ct)
        {
            CalculatePayrollRequestDto request = ApiRequestMapper.MapAndValidate<CalculatePayrollRequestDto, CalculatePayrollRequestDto>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<PayrollSummaryDto> data = await _service.CalculatePayrollAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<List<PayrollSummaryDto>>.Ok(data, "Tính lương chuẩn Việt Nam thành công."));
        }

        [HttpGet("payroll")]
        [HrmAuthorize("HRM.Payroll.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<List<PayrollSummaryDto>>>> GetPayroll(
            [FromQuery] string periodId, [FromQuery] string? employeeId, CancellationToken ct)
            => Ok(ResponseExtention<List<PayrollSummaryDto>>.Ok(await _service.GetPayrollSummariesAsync(periodId, employeeId, ct)));
    }
}
