using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_ShiftAttendanceRepository
    {
        Task<List<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<WorkShiftDto>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(EmployeeShiftScheduleDto request, string? updatedBy, CancellationToken ct = default);
        Task<long> CheckInAsync(AttendanceCheckRequestDto request, DateTime checkInTime, string? updatedBy, CancellationToken ct = default);
        Task<int> CheckOutAsync(AttendanceCheckRequestDto request, DateTime checkOutTime, string? updatedBy, CancellationToken ct = default);
        Task<List<AttendanceDetailDto>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateLeaveRequestAsync(LeaveRequestDto request, CancellationToken ct = default);
        Task<long> CreateOvertimeRequestAsync(OvertimeRequestDto request, CancellationToken ct = default);
    }
}
