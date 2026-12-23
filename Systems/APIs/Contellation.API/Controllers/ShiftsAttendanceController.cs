// Thêm mới: Controller quản lý ca làm việc (Part-time, Ca gãy, Hành chính, Ca đêm), phân ca, chấm công, nghỉ phép và tăng ca.
using BLL.HRM;
using Contellation.API.Middleware;
using DTO.HRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [Route("api/hrm")]
    public sealed class ShiftsAttendanceController : ControllerBase
    {
        private readonly In_ShiftAttendanceService _service;

        public ShiftsAttendanceController(In_ShiftAttendanceService service)
        {
            _service = service;
        }

        [HttpGet("shifts/types")]
        [HrmAuthorize]
        public async Task<ActionResult<ApiResponse<List<ShiftTypeDto>>>> GetShiftTypes(CancellationToken ct)
            => Ok(ApiResponse<List<ShiftTypeDto>>.Ok(await _service.GetShiftTypesAsync(ct)));

        [HttpGet("shifts")]
        [HrmAuthorize]
        public async Task<ActionResult<ApiResponse<List<WorkShiftDto>>>> GetShifts([FromQuery] string? shiftTypeId, CancellationToken ct)
            => Ok(ApiResponse<List<WorkShiftDto>>.Ok(await _service.GetWorkShiftsAsync(shiftTypeId, ct)));

        [HttpPost("schedules")]
        [HrmAuthorize("HRM.Shift.Manage")]
        public async Task<ActionResult<ApiResponse<long>>> CreateSchedule([FromBody] EmployeeShiftScheduleDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            long id = await _service.CreateScheduleAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ApiResponse<long>.Ok(id, "Phân ca làm việc thành công."));
        }

        [HttpPost("attendance/check-in")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<ApiResponse<long>>> CheckIn([FromBody] AttendanceCheckRequestDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            long id = await _service.CheckInAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ApiResponse<long>.Ok(id, "Chấm công vào thành công."));
        }

        [HttpPost("attendance/check-out")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<ApiResponse<object>>> CheckOut([FromBody] AttendanceCheckRequestDto request, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.CheckOutAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ApiResponse<object>.Ok(null, "Chấm công ra thành công."));
        }

        [HttpGet("attendance")]
        [HrmAuthorize("HRM.Attendance.Read")]
        public async Task<ActionResult<ApiResponse<List<AttendanceDetailDto>>>> GetAttendance(
            [FromQuery] string? employeeId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken ct)
            => Ok(ApiResponse<List<AttendanceDetailDto>>.Ok(await _service.GetAttendanceDetailsAsync(employeeId, fromDate, toDate, ct)));

        [HttpPost("leaves")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<ApiResponse<long>>> CreateLeave([FromBody] LeaveRequestDto request, CancellationToken ct)
            => Ok(ApiResponse<long>.Ok(await _service.CreateLeaveRequestAsync(request, ct), "Gửi đơn nghỉ phép thành công."));

        [HttpPost("overtimes")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<ApiResponse<long>>> CreateOvertime([FromBody] OvertimeRequestDto request, CancellationToken ct)
            => Ok(ApiResponse<long>.Ok(await _service.CreateOvertimeRequestAsync(request, ct), "Đăng ký tăng ca thành công."));
    }
}
