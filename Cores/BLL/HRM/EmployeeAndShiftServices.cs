// Thêm mới: Dịch vụ nghiệp vụ BLL cho phân hệ 1 (Nhân sự & Địa chỉ VN 3 cấp) và phân hệ 2 (Ca làm việc & Chấm công).
using DAL.HRM;
using DTO.HRM;

namespace BLL.HRM
{
    public interface In_EmployeeService
    {
        Task<List<EmployeeProfileDto>> GetEmployeesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default);
        Task<EmployeeProfileDto> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default);
        Task CreateEmployeeAsync(CreateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task UpdateEmployeeAsync(string employeeId, UpdateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task DeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default);
        Task<List<EmployeeAddressDto>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeAddressAsync(string employeeId, CreateEmployeeAddressRequestDto request, CancellationToken ct = default);
        Task<int> AddEmployeeContactAsync(EmployeeContactDto request, string? updatedBy, CancellationToken ct = default);
        Task<List<VnProvinceDto>> GetProvincesAsync(CancellationToken ct = default);
        Task<List<VnDistrictDto>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default);
        Task<List<VnWardDto>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default);
        Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<CompanyPositionDto>> GetPositionsAsync(CancellationToken ct = default);
    }

    public sealed class EmployeeService : In_EmployeeService
    {
        private readonly In_EmployeeRepository _repo;

        public EmployeeService(In_EmployeeRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<EmployeeProfileDto>> GetEmployeesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default)
            => _repo.GetEmployeeProfilesAsync(departmentId, keyword, ct);

        public async Task<EmployeeProfileDto> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default)
        {
            EmployeeProfileDto? profile = await _repo.GetEmployeeProfileByIdAsync(employeeId, ct).ConfigureAwait(false);
            if (profile is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
            return profile;
        }

        public async Task CreateEmployeeAsync(CreateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.CreateEmployeeAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task UpdateEmployeeAsync(string employeeId, UpdateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            int affected = await _repo.UpdateEmployeeAsync(employeeId, request, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException($"Không tìm thấy nhân sự '{employeeId}' để cập nhật.", 404, "EMPLOYEE_NOT_FOUND");
        }

        public async Task DeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default)
        {
            int affected = await _repo.SoftDeleteEmployeeAsync(employeeId, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException($"Không tìm thấy nhân sự '{employeeId}' để xóa.", 404, "EMPLOYEE_NOT_FOUND");
        }

        public Task<List<EmployeeAddressDto>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default)
            => _repo.GetEmployeeAddressesAsync(employeeId, ct);

        public async Task<int> AddEmployeeAddressAsync(string employeeId, CreateEmployeeAddressRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.AddEmployeeAddressAsync(employeeId, request, ct).ConfigureAwait(false);
        }

        public async Task<int> AddEmployeeContactAsync(EmployeeContactDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.UpsertEmployeeContactAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<VnProvinceDto>> GetProvincesAsync(CancellationToken ct = default) => _repo.GetProvincesAsync(ct);
        public Task<List<VnDistrictDto>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default) => _repo.GetDistrictsByProvinceAsync(provinceId, ct);
        public Task<List<VnWardDto>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default) => _repo.GetWardsByDistrictAsync(districtId, ct);
        public Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default) => _repo.GetDepartmentsAsync(ct);
        public Task<List<CompanyPositionDto>> GetPositionsAsync(CancellationToken ct = default) => _repo.GetPositionsAsync(ct);
    }

    public interface In_ShiftAttendanceService
    {
        Task<List<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<WorkShiftDto>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(EmployeeShiftScheduleDto request, string? updatedBy, CancellationToken ct = default);
        Task<long> CheckInAsync(AttendanceCheckRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task CheckOutAsync(AttendanceCheckRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task<List<AttendanceDetailDto>> GetAttendanceDetailsAsync(string? employeeId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
        Task<long> CreateLeaveRequestAsync(LeaveRequestDto request, CancellationToken ct = default);
        Task<long> CreateOvertimeRequestAsync(OvertimeRequestDto request, CancellationToken ct = default);
    }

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
