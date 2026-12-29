// Thêm mới: Controller mẫu phân hệ CRM được bảo vệ bằng [ContellationModule("CRM")] (chỉ biên dịch khi UseContellationCrm=true).
using BLL.Interfaces.CRM;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using Contellation.General.Interfaces.Server;
using DTO.CRM;
using DTO.Interfaces.Configs;
using DTO.Interfaces.CRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.CRM.Controllers
{
    [ApiController]
    [Route("api/crm/customers")]
    [HrmAuthorize]
    [ContellationModule("CRM")]
    public sealed class CrmCustomersController : ControllerBase
    {
        private readonly In_CrmCustomerService _service;

        public CrmCustomersController(In_CrmCustomerService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetList([FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, SearchKeyword = keyword };
            if (!string.IsNullOrWhiteSpace(keyword))
                filter.SearchColumns.AddRange(new[] { nameof(En_CrmCustomer.CustomerCode), nameof(En_CrmCustomer.FullName) });
            return Ok(ResponseExtention<object>.Ok(await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> Create([FromBody] object request, CancellationToken ct)
        {
            In_CrmCustomer payload = ApiRequestMapper.MapAndValidate<In_CrmCustomer, En_CrmCustomer>(request);
            await _service.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo khách hàng CRM thành công."));
        }
    }
}
