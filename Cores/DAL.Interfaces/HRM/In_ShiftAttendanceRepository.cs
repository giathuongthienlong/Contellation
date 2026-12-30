// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_ShiftAttendanceRepository
    {
        Task<List<In_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<In_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        // Thêm mới: Tạo ca làm việc mới cùng các khung giờ ca gãy (WorkShiftSegment) qua bộ sinh truy vấn tự động.
        Task<string> CreateWorkShiftAsync(In_WorkShift shift, CancellationToken ct = default);
        // Thêm mới: Lấy danh sách phân ca nhân sự theo khoảng ngày để hiển thị trên màn hình 03.2 Phân ca & Chấm công.
        Task<List<In_EmployeeShiftSchedule>> GetSchedulesAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, string? updatedBy, CancellationToken ct = default);
        Task<long> CheckInAsync(In_AttendanceCheckRequest request, DateTime checkInTime, string? updatedBy, CancellationToken ct = default);
        Task<int> CheckOutAsync(In_AttendanceCheckRequest request, DateTime checkOutTime, string? updatedBy, CancellationToken ct = default);
        Task<List<In_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateLeaveRequestAsync(In_LeaveRequest request, CancellationToken ct = default);
        Task<long> CreateOvertimeRequestAsync(In_OvertimeRequest request, CancellationToken ct = default);
    }
}
