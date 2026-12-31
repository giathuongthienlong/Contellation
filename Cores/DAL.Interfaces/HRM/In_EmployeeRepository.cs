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
        // Thêm mới: Kiểm tra tồn tại Phường/Xã mới hoặc cũ trước khi lưu địa chỉ.
        /// <summary>Kiểm tra Phường/Xã có tồn tại trong mô hình được chỉ định.</summary>
        /// <param name="wardId">Mã Phường/Xã.</param>
        /// <param name="legacy">True để kiểm tra danh mục cũ; false để kiểm tra danh mục mới.</param>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>True nếu Phường/Xã tồn tại.</returns>
        Task<bool> WardExistsAsync(int wardId, bool legacy, CancellationToken ct = default);

        Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default);
    }
}
