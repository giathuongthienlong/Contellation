// Thêm mới: Controller quan hệ gia đình, tài khoản ngân hàng, giấy tờ hẹn nộp (cảnh báo quá hạn) và đánh giá thử việc nhân sự (A6).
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
    [Route("api/hrm/employee-records")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    [ContellationEndpointAuthorize]
    public sealed class EmployeeRecordsController : ControllerBase
    {
        private readonly In_EmployeeFamilyService _familyService;
        private readonly In_EmployeeBankAccountService _bankService;
        private readonly In_EmployeeRequiredDocumentService _docService;
        private readonly In_EmployeeProbationEvaluationService _probationService;

        public EmployeeRecordsController(
            In_EmployeeFamilyService familyService,
            In_EmployeeBankAccountService bankService,
            In_EmployeeRequiredDocumentService docService,
            In_EmployeeProbationEvaluationService probationService)
        {
            _familyService = familyService;
            _bankService = bankService;
            _docService = docService;
            _probationService = probationService;
        }

        [HttpGet("family")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetFamily([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeFamily.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _familyService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost("family")]
        public async Task<ActionResult<In_ApiResponse<object>>> AddFamily([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeFamily payload = ApiRequestMapper.MapAndValidate<In_EmployeeFamily, En_EmployeeFamily>(request);
            int id = await _familyService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Thêm thông tin quan hệ gia đình thành công."));
        }

        [HttpGet("bank-accounts")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetBankAccounts([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeBankAccount.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _bankService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost("bank-accounts")]
        public async Task<ActionResult<In_ApiResponse<object>>> AddBankAccount([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeBankAccount payload = ApiRequestMapper.MapAndValidate<In_EmployeeBankAccount, En_EmployeeBankAccount>(request);
            int id = await _bankService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Thêm tài khoản ngân hàng thành công."));
        }

        [HttpGet("required-documents")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetRequiredDocuments([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeRequiredDocument.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _docService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpGet("required-documents/overdue")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetOverdueDocuments([FromQuery] DateTime? asOfDate, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _docService.GetOverdueDocumentsAsync(HttpContext.GetHrmPrincipal()!, asOfDate, ct)));

        [HttpPost("required-documents")]
        public async Task<ActionResult<In_ApiResponse<object>>> AddRequiredDocument([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeRequiredDocument payload = ApiRequestMapper.MapAndValidate<In_EmployeeRequiredDocument, En_EmployeeRequiredDocument>(request);
            int id = await _docService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Thêm giấy tờ hẹn nộp thành công."));
        }

        [HttpGet("probation-evaluations")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetProbations([FromQuery] string? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals[nameof(En_EmployeeProbationEvaluation.IdEmployee)] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _probationService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost("probation-evaluations")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateProbation([FromBody] object request, CancellationToken ct)
        {
            In_EmployeeProbationEvaluation payload = ApiRequestMapper.MapAndValidate<In_EmployeeProbationEvaluation, En_EmployeeProbationEvaluation>(request);
            int id = await _probationService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Tạo phiếu đánh giá thử việc thành công."));
        }

        [HttpPost("probation-evaluations/{id:int}/approve")]
        public async Task<ActionResult<In_ApiResponse<object>>> ApproveProbation(int id, [FromQuery] string result = "Passed", [FromQuery] string? comments = null, CancellationToken ct = default)
        {
            await _probationService.ApproveEvaluationAsync(HttpContext.GetHrmPrincipal()!, id, result, comments, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã duyệt kết quả đánh giá thử việc."));
        }
    }
}
