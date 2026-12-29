// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_ShiftAttendanceService
    {
        Task<List<In_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<In_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, string? updatedBy, CancellationToken ct = default);
        Task<long> CheckInAsync(In_AttendanceCheckRequest request, string? updatedBy, CancellationToken ct = default);
        Task CheckOutAsync(In_AttendanceCheckRequest request, string? updatedBy, CancellationToken ct = default);
        Task<List<In_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateLeaveRequestAsync(In_LeaveRequest request, CancellationToken ct = default);
        Task<long> CreateOvertimeRequestAsync(In_OvertimeRequest request, CancellationToken ct = default);
    }
}
