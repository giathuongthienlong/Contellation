using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using DTO.HRM;

namespace BLL.HRM
{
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
}
