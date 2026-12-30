// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_EmployeeService
    {
        Task<List<In_EmployeeProfile>> GetEmployeesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default);
        Task<In_EmployeeProfile> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default);
        Task CreateEmployeeAsync(In_CreateEmployeeRequest request, string? updatedBy, CancellationToken ct = default);
        Task UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, string? updatedBy, CancellationToken ct = default);
        Task DeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default);
        Task<List<In_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default);
        // Thêm mới: Lấy danh sách thông tin liên hệ nhân sự trong phạm vi công ty được phép đọc.
        Task<List<In_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeContactAsync(In_EmployeeContact request, string? updatedBy, CancellationToken ct = default);
        Task<List<In_VnProvince>> GetProvincesAsync(CancellationToken ct = default);
        Task<List<In_VnDistrict>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default);
        Task<List<In_VnWard>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default);
        Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default);
    }
}
