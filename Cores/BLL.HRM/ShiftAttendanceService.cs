using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using DTO.HRM;

namespace BLL.HRM
{

    public sealed class ShiftAttendanceService : In_ShiftAttendanceService
    {
        private readonly In_ShiftAttendanceRepository _repo;

        public ShiftAttendanceService(In_ShiftAttendanceRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct = default) => _repo.GetShiftTypesAsync(ct);
        public Task<List<WorkShiftDto>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default) => _repo.GetWorkShiftsAsync(shiftTypeId, ct);

        public async Task<long> CreateScheduleAsync(EmployeeShiftScheduleDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CreateScheduleAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task<long> CheckInAsync(AttendanceCheckRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CheckInAsync(request, DateTime.Now, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task CheckOutAsync(AttendanceCheckRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            int affected = await _repo.CheckOutAsync(request, DateTime.Now, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException("Không tìm thấy phiên chấm công vào (Check-in) chưa kết thúc cho ca này.", 404, "CHECKIN_NOT_FOUND");
        }

        public Task<List<AttendanceDetailDto>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
            => _repo.GetAttendanceDetailsAsync(employeeId, fromDate, toDate, ct);

        public async Task<long> CreateLeaveRequestAsync(LeaveRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDate.Date < request.FromDate.Date)
                throw new HrmBusinessException("Ngày kết thúc nghỉ phép không được nhỏ hơn ngày bắt đầu.", 400, "INVALID_DATE_RANGE");
            return await _repo.CreateLeaveRequestAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<long> CreateOvertimeRequestAsync(OvertimeRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CreateOvertimeRequestAsync(request, ct).ConfigureAwait(false);
        }
    }
}
