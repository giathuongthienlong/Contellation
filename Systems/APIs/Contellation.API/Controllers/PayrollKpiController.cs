// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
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
        public async Task<ActionResult<In_ApiResponse<List<In_PayrollPeriod>>>> GetPeriods(CancellationToken ct)
            => Ok(ResponseExtention<List<In_PayrollPeriod>>.Ok(await _service.GetPeriodsAsync(ct)));

        [HttpPost("periods")]
        [HrmAuthorize("HRM.Payroll.Calculate")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreatePeriod([FromBody] object requestObj, CancellationToken ct)
        {
            In_PayrollPeriod request = ApiRequestMapper.MapAndValidate<In_PayrollPeriod, En_PayrollPeriod>(requestObj);
            await _service.CreatePeriodAsync(request, ct);
            return Ok(ResponseExtention<object>.Ok(new { request.PeriodId }, "Tạo kỳ lương thành công."));
        }

        [HttpPost("kpi/calculate")]
        [HrmAuthorize("HRM.KPI.Calculate")]
        public async Task<ActionResult<In_ApiResponse<List<In_EmployeeKpiDetail>>>> CalculateKpi([FromBody] object requestObj, CancellationToken ct)
        {
            In_PeriodEmployeeRequest request = ApiRequestMapper.MapAndValidate<In_PeriodEmployeeRequest, En_CalculateKpiRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<In_EmployeeKpiDetail> data = await _service.CalculateKpiAsync(request, principal.EmployeeId ?? principal.Username, ct);
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            return Ok(ResponseExtention<List<In_EmployeeKpiDetail>>.Ok(data, "Tính KPI từ Bảng theo dõi công việc thành công."));
        }

        [HttpGet("kpi")]
        [HrmAuthorize("HRM.KPI.Read")]
        public async Task<ActionResult<In_ApiResponse<List<In_EmployeeKpiDetail>>>> GetKpi(
            [FromQuery] string periodId, [FromQuery] string? employeeId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_EmployeeKpiDetail>>.Ok(await _service.GetKpiDetailsAsync(periodId, employeeId, ct)));

        [HttpPost("payroll/calculate")]
        [HrmAuthorize("HRM.Payroll.Calculate")]
        public async Task<ActionResult<In_ApiResponse<List<In_PayrollSummary>>>> CalculatePayroll([FromBody] object requestObj, CancellationToken ct)
        {
            In_PeriodEmployeeRequest request = ApiRequestMapper.MapAndValidate<In_PeriodEmployeeRequest, En_CalculateKpiRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            List<In_PayrollSummary> data = await _service.CalculatePayrollAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<List<In_PayrollSummary>>.Ok(data, "Tính lương chuẩn Việt Nam thành công."));
        }

        [HttpGet("payroll")]
        [HrmAuthorize("HRM.Payroll.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<List<In_PayrollSummary>>>> GetPayroll(
            [FromQuery] string periodId, [FromQuery] string? employeeId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_PayrollSummary>>.Ok(await _service.GetPayrollSummariesAsync(periodId, employeeId, ct)));
    }
}
