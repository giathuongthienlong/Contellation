// Thêm mới: Controller cấu hình danh sách Wi-Fi nội bộ (SSID/BSSID) và dải IP/CIDR cho phép chấm công trên Mobile.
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
    [Route("api/hrm/attendance-wifi-rules")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class AttendanceWifiRulesController : ControllerBase
    {
        private readonly In_CompanyWifiRuleService _service;

        public AttendanceWifiRulesController(In_CompanyWifiRuleService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRules([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_CompanyWifiRule.RuleName) };
            var res = await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateRule([FromBody] object request, CancellationToken ct)
        {
            In_CompanyWifiRule payload = ApiRequestMapper.MapAndValidate<In_CompanyWifiRule, En_CompanyWifiRule>(request);
            if (string.IsNullOrWhiteSpace(payload.Id))
                payload.Id = "WIFI_" + DateTime.UtcNow.ToString("yyMMddHHmmss");
            await _service.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Đã thêm quy tắc Wi-Fi nội bộ."));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<In_ApiResponse<object>>> UpdateRule(string id, [FromBody] object request, CancellationToken ct)
        {
            In_CompanyWifiRule payload = ApiRequestMapper.MapAndValidate<In_CompanyWifiRule, En_CompanyWifiRule>(request);
            payload.Id = id;
            await _service.UpdateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Đã cập nhật quy tắc Wi-Fi nội bộ."));
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<In_ApiResponse<object>>> DeleteRule(string id, CancellationToken ct)
        {
            await _service.DeleteAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xóa quy tắc Wi-Fi nội bộ."));
        }
    }
}
