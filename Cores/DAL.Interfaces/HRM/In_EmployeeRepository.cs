// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_EmployeeRepository
    {
        Task<List<In_EmployeeProfile>> GetEmployeeProfilesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default);
        Task<In_EmployeeProfile?> GetEmployeeProfileByIdAsync(string employeeId, CancellationToken ct = default);
        // Thêm mới: Lấy CompanyId của nhân viên trong phạm vi đọc của request (null nếu không thấy) để kiểm tra quyền ghi lên dữ liệu con.
        Task<string?> GetEmployeeCompanyIdAsync(string employeeId, CancellationToken ct = default);
        Task CreateEmployeeAsync(In_CreateEmployeeRequest request, string? updatedBy, CancellationToken ct = default);
        Task<int> UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, string? updatedBy, CancellationToken ct = default);
        Task<int> SoftDeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default);
        Task<List<In_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default);
        // Thêm mới: Lấy danh sách liên hệ (điện thoại, email, liên hệ khẩn cấp) của nhân sự cho tab Liên hệ & Địa chỉ trên WPF.
        Task<List<In_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default);
        Task<int> UpsertEmployeeContactAsync(In_EmployeeContact request, string? updatedBy, CancellationToken ct = default);
        Task<List<In_VnProvince>> GetProvincesAsync(CancellationToken ct = default);
        Task<List<In_VnDistrict>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default);
        Task<List<In_VnWard>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default);
        Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default);
    }
}
