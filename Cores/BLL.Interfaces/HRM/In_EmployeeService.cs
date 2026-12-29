using DTO.HRM;

namespace BLL.Interfaces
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
}
