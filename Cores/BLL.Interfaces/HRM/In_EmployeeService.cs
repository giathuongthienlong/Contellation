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
        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetProvinces2025Async để lấy 34 Tỉnh/Thành phố mới.")]
        Task<List<In_VnProvince>> GetProvincesAsync(CancellationToken ct = default);
        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Địa giới từ 01/07/2025 không còn cấp Quận/Huyện; dùng GetWardsByProvince2025Async.")]
        Task<List<In_VnDistrict>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default);
        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetWardsByProvince2025Async để lấy Phường/Xã theo Tỉnh/Thành phố mới.")]
        Task<List<In_VnWard>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default);

        // Thêm mới: Danh mục hành chính 2 cấp có hiệu lực từ 01/07/2025.
        /// <summary>Lấy 34 Tỉnh/Thành phố theo địa giới mới.</summary>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Tỉnh/Thành phố mới.</returns>
        Task<List<In_VnProvince2025>> GetProvinces2025Async(CancellationToken ct = default);
        /// <summary>Lấy Phường/Xã/Đặc khu trực thuộc Tỉnh/Thành phố mới.</summary>
        /// <param name="provinceId">Mã Tỉnh/Thành phố mới.</param>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Phường/Xã/Đặc khu.</returns>
        Task<List<In_VnWard2025>> GetWardsByProvince2025Async(int provinceId, CancellationToken ct = default);
        Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default);
    }
}
