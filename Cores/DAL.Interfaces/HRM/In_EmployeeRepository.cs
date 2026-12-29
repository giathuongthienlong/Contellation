using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_EmployeeRepository
    {
        Task<List<EmployeeProfileDto>> GetEmployeeProfilesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default);
        Task<EmployeeProfileDto?> GetEmployeeProfileByIdAsync(string employeeId, CancellationToken ct = default);
        Task CreateEmployeeAsync(CreateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task<int> UpdateEmployeeAsync(string employeeId, UpdateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task<int> SoftDeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default);
        Task<List<EmployeeAddressDto>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeAddressAsync(string employeeId, CreateEmployeeAddressRequestDto request, CancellationToken ct = default);
        Task<int> UpsertEmployeeContactAsync(EmployeeContactDto request, string? updatedBy, CancellationToken ct = default);
        Task<List<VnProvinceDto>> GetProvincesAsync(CancellationToken ct = default);
        Task<List<VnDistrictDto>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default);
        Task<List<VnWardDto>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default);
        Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<CompanyPositionDto>> GetPositionsAsync(CancellationToken ct = default);
    }
}
