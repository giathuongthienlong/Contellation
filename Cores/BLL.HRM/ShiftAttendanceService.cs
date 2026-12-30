using BLL.Interfaces.HRM;
// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using Contellation.General.Interfaces.Server;
using DTO.HRM;

namespace BLL.HRM
{

    public sealed class ShiftAttendanceService : In_ShiftAttendanceService
    {
        private readonly In_ShiftAttendanceRepository _repo;
        // Thêm mới: Dùng để kiểm tra công ty của nhân viên trước khi ghi lịch ca, chấm công, đơn nghỉ/tăng ca.
        private readonly In_EmployeeRepository _employeeRepo;
        // Thêm mới: Kiểm tra khóa kỳ công trước khi ghi phân ca hoặc chấm công.
        private readonly In_AttendancePeriodService? _periodService;

        public ShiftAttendanceService(In_ShiftAttendanceRepository repo, In_EmployeeRepository employeeRepo, In_AttendancePeriodService? periodService = null)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _employeeRepo = employeeRepo ?? throw new ArgumentNullException(nameof(employeeRepo));
            _periodService = periodService;
        }

        // Thêm mới: Chặn ghi lịch ca hoặc chấm công nếu kỳ công chứa ngày làm việc đang bị khóa hoặc đã đóng.
        private async Task EnsurePeriodOpenAsync(DateTime workDate, CancellationToken ct)
        {
            if (_periodService is null) return;
            string activeCompany = SqlTenantScopeAccessor.Current?.ActiveCompanyId ?? string.Empty;
            if (string.IsNullOrWhiteSpace(activeCompany)) return;
            await _periodService.EnsurePeriodUnlockedAsync(new HrmJwtPrincipal { ActiveCompanyId = activeCompany }, workDate, ct).ConfigureAwait(false);
        }

        // Thêm mới: Các bảng lịch ca/đơn từ có thể không được lọc trực tiếp, nên kiểm tra nhân viên thuộc công ty đang làm việc.
        private async Task EnsureEmployeeWritableAsync(string employeeId, CancellationToken ct)
        {
            string? companyId = await _employeeRepo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
            if (companyId is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy nhân sự có mã '{employeeId}'.", "EMPLOYEE_NOT_FOUND");
        }

        public Task<List<In_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default) => _repo.GetShiftTypesAsync(ct);
        public Task<List<In_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default) => _repo.GetWorkShiftsAsync(shiftTypeId, ct);

        // Thêm mới: Kiểm tra dữ liệu đầu vào rồi tạo mới ca làm việc (Hành chính, Part-time, Ca gãy kèm khung giờ).
        public Task<string> CreateWorkShiftAsync(In_WorkShift shift, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(shift.ShiftCode))
                throw new HrmBusinessException("Mã ca làm việc không được để trống.", 400, "INVALID_SHIFT_CODE");
            if (string.IsNullOrWhiteSpace(shift.ShiftName))
                throw new HrmBusinessException("Tên ca làm việc không được để trống.", 400, "INVALID_SHIFT_NAME");
            if (string.IsNullOrWhiteSpace(shift.ShiftTypeId))
                throw new HrmBusinessException("Loại ca làm việc không được để trống.", 400, "INVALID_SHIFT_TYPE");
            return _repo.CreateWorkShiftAsync(shift, ct);
        }

        // Thêm mới: Lấy danh sách phân ca nhân sự trong phạm vi công ty hiện tại.
        public Task<List<In_EmployeeShiftSchedule>> GetSchedulesAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
            => _repo.GetSchedulesAsync(employeeId, fromDate, toDate, ct);

        public async Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, string? updatedBy, CancellationToken ct = default)
        {
            await EnsurePeriodOpenAsync(request.WorkDate, ct).ConfigureAwait(false);
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chỉ cho thao tác trên nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);
            return await _repo.CreateScheduleAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task<long> CheckInAsync(In_AttendanceCheckRequest request, string? updatedBy, CancellationToken ct = default)
        {
            await EnsurePeriodOpenAsync(request.WorkDate ?? DateTime.Today, ct).ConfigureAwait(false);
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chỉ cho thao tác trên nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);
            return await _repo.CheckInAsync(request, DateTime.Now, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task CheckOutAsync(In_AttendanceCheckRequest request, string? updatedBy, CancellationToken ct = default)
        {
            await EnsurePeriodOpenAsync(request.WorkDate ?? DateTime.Today, ct).ConfigureAwait(false);
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chỉ cho thao tác trên nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);
            int affected = await _repo.CheckOutAsync(request, DateTime.Now, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException("Không tìm thấy phiên chấm công vào (Check-in) chưa kết thúc cho ca này.", 404, "CHECKIN_NOT_FOUND");
        }

        public Task<List<In_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
            => _repo.GetAttendanceDetailsAsync(employeeId, fromDate, toDate, ct);

        public async Task<long> CreateLeaveRequestAsync(In_LeaveRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDate.Date < request.FromDate.Date)
                throw new HrmBusinessException("Ngày kết thúc nghỉ phép không được nhỏ hơn ngày bắt đầu.", 400, "INVALID_DATE_RANGE");
            // Thêm mới: Chỉ cho thao tác trên nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);

            return await _repo.CreateLeaveRequestAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<long> CreateOvertimeRequestAsync(In_OvertimeRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chỉ cho thao tác trên nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);
            return await _repo.CreateOvertimeRequestAsync(request, ct).ConfigureAwait(false);
        }
    }
}
