// Thêm mới: Controller quản lý Tài sản công ty & Cấp phát/Thu hồi tài sản (module HRM, đa công ty).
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
    [Route("api/hrm/assets")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class AssetsController : ControllerBase
    {
        private readonly In_CompanyAssetService _assetService;
        private readonly In_EmployeeAssetAssignmentService _assignService;

        public AssetsController(In_CompanyAssetService assetService, In_EmployeeAssetAssignmentService assignService)
        {
            _assetService = assetService;
            _assignService = assignService;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAssets([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _assetService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct)));

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateAsset([FromBody] object request, CancellationToken ct)
        {
            In_CompanyAsset payload = ApiRequestMapper.MapAndValidate<In_CompanyAsset, En_CompanyAsset>(request);
            await _assetService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Thêm tài sản thành công."));
        }

        [HttpGet("assignments")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetAssignments([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_EmployeeAssetAssignment.AssignedDate), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeAssetAssignment.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _assignService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost("assignments")]
        public async Task<ActionResult<In_ApiResponse<object>>> AssignAsset([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeAssetAssignment payload = ApiRequestMapper.MapAndValidate<In_EmployeeAssetAssignment, En_EmployeeAssetAssignment>(request);
            int id = await _assignService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Cấp phát tài sản thành công."));
        }
    }
}
