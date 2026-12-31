// Thêm mới: Controller quản lý Khóa đào tạo & Ghi danh (module HRM, đa công ty).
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
    [Route("api/hrm/training")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class TrainingController : ControllerBase
    {
        private readonly In_TrainingCourseService _courseService;
        private readonly In_TrainingEnrollmentService _enrollService;

        public TrainingController(In_TrainingCourseService courseService, In_TrainingEnrollmentService enrollService)
        {
            _courseService = courseService;
            _enrollService = enrollService;
        }

        [HttpGet("courses")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetCourses([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
            => Ok(ResponseExtention<object>.Ok(await _courseService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, new SqlQueryFilter { PageIndex = page, PageSize = pageSize }, ct)));

        [HttpPost("courses")]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateCourse([FromBody] object request, CancellationToken ct)
        {
            In_TrainingCourse payload = ApiRequestMapper.MapAndValidate<In_TrainingCourse, En_TrainingCourse>(request);
            await _courseService.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Tạo khóa đào tạo thành công."));
        }

        // Thêm mới: Endpoint đọc danh sách ghi danh đào tạo (lọc theo khóa học / nhân viên) cho màn hình 05.3.
        [HttpGet("enrollments")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetEnrollments(
            [FromQuery] string? courseId = null,
            [FromQuery] string? employeeId = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize };
            if (!string.IsNullOrWhiteSpace(courseId)) filter.Equals["IdCourse"] = courseId.Trim();
            if (!string.IsNullOrWhiteSpace(employeeId)) filter.Equals["IdEmployee"] = employeeId.Trim();
            return Ok(ResponseExtention<object>.Ok(await _enrollService.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct)));
        }

        [HttpPost("enrollments")]
        public async Task<ActionResult<In_ApiResponse<object>>> Enroll([FromBody] object request, CancellationToken ct)
        {
            In_TrainingEnrollment payload = ApiRequestMapper.MapAndValidate<In_TrainingEnrollment, En_TrainingEnrollment>(request);
            int id = await _enrollService.CreateAndGetIdAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(new { Id = id }, "Ghi danh đào tạo thành công."));
        }
    }
}
