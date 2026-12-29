// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
// Thêm mới: Controller quản lý ca làm việc (Part-time, Ca gãy, Hành chính, Ca đêm), phân ca, chấm công, nghỉ phép và tăng ca.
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
    public sealed class ShiftsAttendanceController : ControllerBase
    {
        private readonly In_ShiftAttendanceService _service;

        public ShiftsAttendanceController(In_ShiftAttendanceService service)
        {
            _service = service;
        }

        [HttpGet("shifts/types")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_ShiftType>>>> GetShiftTypes(CancellationToken ct)
            => Ok(ResponseExtention<List<In_ShiftType>>.Ok(await _service.GetShiftTypesAsync(ct)));

        [HttpGet("shifts")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_WorkShift>>>> GetShifts([FromQuery] string? shiftTypeId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_WorkShift>>.Ok(await _service.GetWorkShiftsAsync(shiftTypeId, ct)));

        [HttpPost("schedules")]
        [HrmAuthorize("HRM.Shift.Manage")]
        public async Task<ActionResult<In_ApiResponse<long>>> CreateSchedule([FromBody] object requestObj, CancellationToken ct)
        {
            In_EmployeeShiftSchedule request = ApiRequestMapper.MapAndValidate<In_EmployeeShiftSchedule, En_EmployeeShiftSchedule>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            long id = await _service.CreateScheduleAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<long>.Ok(id, "Phân ca làm việc thành công."));
        }

        [HttpPost("attendance/check-in")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<In_ApiResponse<long>>> CheckIn([FromBody] object requestObj, CancellationToken ct)
        {
            In_AttendanceCheckRequest request = ApiRequestMapper.MapAndValidate<In_AttendanceCheckRequest, En_AttendanceCheckRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            long id = await _service.CheckInAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<long>.Ok(id, "Chấm công vào thành công."));
        }

        [HttpPost("attendance/check-out")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<In_ApiResponse<object>>> CheckOut([FromBody] object requestObj, CancellationToken ct)
        {
            In_AttendanceCheckRequest request = ApiRequestMapper.MapAndValidate<In_AttendanceCheckRequest, En_AttendanceCheckRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.CheckOutAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Chấm công ra thành công."));
        }

        [HttpGet("attendance")]
        [HrmAuthorize("HRM.Attendance.Read")]
        public async Task<ActionResult<In_ApiResponse<List<In_AttendanceDetail>>>> GetAttendance(
            [FromQuery] string? employeeId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken ct)
            => Ok(ResponseExtention<List<In_AttendanceDetail>>.Ok(await _service.GetAttendanceDetailsAsync(employeeId, fromDate, toDate, ct)));

        [HttpPost("leaves")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<In_ApiResponse<long>>> CreateLeave([FromBody] object requestObj, CancellationToken ct)
            {
            In_LeaveRequest request = ApiRequestMapper.MapAndValidate<In_LeaveRequest, En_LeaveRequest>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.CreateLeaveRequestAsync(request, ct), "Gửi đơn nghỉ phép thành công."));
        }

        [HttpPost("overtimes")]
        [HrmAuthorize("HRM.Attendance.CheckIn")]
        public async Task<ActionResult<In_ApiResponse<long>>> CreateOvertime([FromBody] object requestObj, CancellationToken ct)
            {
            In_OvertimeRequest request = ApiRequestMapper.MapAndValidate<In_OvertimeRequest, En_OvertimeRequest>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.CreateOvertimeRequestAsync(request, ct), "Đăng ký tăng ca thành công."));
        }
    }
}
