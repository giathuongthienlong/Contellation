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
    public sealed class EmployeeService : In_EmployeeService
    {
        private readonly In_EmployeeRepository _repo;

        public EmployeeService(In_EmployeeRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<In_EmployeeProfile>> GetEmployeesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default)
            => _repo.GetEmployeeProfilesAsync(departmentId, keyword, ct);

        public async Task<In_EmployeeProfile> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default)
        {
            In_EmployeeProfile? profile = await _repo.GetEmployeeProfileByIdAsync(employeeId, ct).ConfigureAwait(false);
            if (profile is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
            return profile;
        }

        public async Task CreateEmployeeAsync(In_CreateEmployeeRequest request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.CreateEmployeeAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chặn công ty mẹ sửa hồ sơ nhân sự thuộc công ty con (trả 403 rõ ràng thay vì 404).
            await EnsureEmployeeWritableAsync(employeeId, ct).ConfigureAwait(false);
            int affected = await _repo.UpdateEmployeeAsync(employeeId, request, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException($"Không tìm thấy nhân sự '{employeeId}' để cập nhật.", 404, "EMPLOYEE_NOT_FOUND");
        }

        public async Task DeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default)
        {
            // Thêm mới: Chặn công ty mẹ xóa hồ sơ nhân sự thuộc công ty con (trả 403 rõ ràng thay vì 404).
            await EnsureEmployeeWritableAsync(employeeId, ct).ConfigureAwait(false);
            int affected = await _repo.SoftDeleteEmployeeAsync(employeeId, updatedBy, ct).ConfigureAwait(false);
            if (affected == 0)
                throw new HrmBusinessException($"Không tìm thấy nhân sự '{employeeId}' để xóa.", 404, "EMPLOYEE_NOT_FOUND");
        }

        public async Task<List<In_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default)
        {
            // Thêm mới: Chỉ trả địa chỉ khi nhân viên thuộc phạm vi đọc của request.
            await EnsureEmployeeReadableAsync(employeeId, ct).ConfigureAwait(false);
            return await _repo.GetEmployeeAddressesAsync(employeeId, ct).ConfigureAwait(false);
        }

        public async Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Chỉ thêm địa chỉ cho nhân viên thuộc công ty đang làm việc.
            await EnsureEmployeeWritableAsync(employeeId, ct).ConfigureAwait(false);
            // Thêm mới: Mỗi địa chỉ phải tham chiếu đúng một Phường/Xã mới hoặc cũ có thật.
#pragma warning disable CS0618 // Vẫn chấp nhận WardId từ client cũ.
            int legacyWardId = request.WardId ?? 0;
#pragma warning restore CS0618
            bool hasNew = request.Ward2025Id.HasValue;
            bool hasLegacy = legacyWardId != 0;
            if (hasNew == hasLegacy || legacyWardId < 0 || (hasNew && request.Ward2025Id!.Value <= 0))
                throw new HrmBusinessException("Vui lòng chọn đúng một Phường/Xã/Đặc khu.", 400, "VALIDATION_ERROR");
            int wardId = hasNew ? request.Ward2025Id!.Value : legacyWardId;
            if (!await _repo.WardExistsAsync(wardId, legacy: !hasNew, ct).ConfigureAwait(false))
                throw new HrmBusinessException("Không tìm thấy Phường/Xã/Đặc khu đã chọn.", 400, "VALIDATION_ERROR");
            return await _repo.AddEmployeeAddressAsync(employeeId, request, ct).ConfigureAwait(false);
        }

        // Thêm mới: Kiểm tra quyền đọc theo phạm vi công ty trước khi trả danh sách liên hệ của nhân sự.
        public async Task<List<In_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default)
        {
            await EnsureEmployeeReadableAsync(employeeId, ct).ConfigureAwait(false);
            return await _repo.GetEmployeeContactsAsync(employeeId, ct).ConfigureAwait(false);
        }

        public async Task<int> AddEmployeeContactAsync(In_EmployeeContact request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Bảng liên hệ không có CompanyId nên phải kiểm tra công ty của nhân viên trước khi ghi.
            await EnsureEmployeeWritableAsync(request.IdEmployee, ct).ConfigureAwait(false);
            return await _repo.UpsertEmployeeContactAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        // Thêm mới: Kiểm tra nhân viên thuộc phạm vi đọc của request.
        private async Task EnsureEmployeeReadableAsync(string employeeId, CancellationToken ct)
        {
            string? companyId = await _repo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
            HrmTenantGuard.EnsureReadable(companyId ?? string.Empty, $"Không tìm thấy nhân sự có mã '{employeeId}'.", "EMPLOYEE_NOT_FOUND");
            if (SqlTenantScopeAccessor.Current is null && companyId is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
        }

        // Thêm mới: Kiểm tra nhân viên thuộc công ty đang làm việc trước khi ghi dữ liệu con.
        private async Task EnsureEmployeeWritableAsync(string employeeId, CancellationToken ct)
        {
            string? companyId = await _repo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
            if (companyId is null)
                throw new HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy nhân sự có mã '{employeeId}'.", "EMPLOYEE_NOT_FOUND");
        }

        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetProvinces2025Async để lấy 34 Tỉnh/Thành phố mới.")]
        public Task<List<In_VnProvince>> GetProvincesAsync(CancellationToken ct = default) => _repo.GetProvincesAsync(ct);
        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Địa giới từ 01/07/2025 không còn cấp Quận/Huyện; dùng GetWardsByProvince2025Async.")]
        public Task<List<In_VnDistrict>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default) => _repo.GetDistrictsByProvinceAsync(provinceId, ct);
        // Sửa: Giữ phương thức cũ để đọc danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetWardsByProvince2025Async để lấy Phường/Xã theo Tỉnh/Thành phố mới.")]
        public Task<List<In_VnWard>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default) => _repo.GetWardsByDistrictAsync(districtId, ct);

        // Thêm mới: Chuyển yêu cầu danh mục hành chính 2 cấp xuống DAL.
        /// <inheritdoc />
        public Task<List<In_VnProvince2025>> GetProvinces2025Async(CancellationToken ct = default)
            => _repo.GetProvinces2025Async(ct);

        /// <inheritdoc />
        public Task<List<In_VnWard2025>> GetWardsByProvince2025Async(int provinceId, CancellationToken ct = default)
        {
            if (provinceId <= 0)
                throw new HrmBusinessException("Tỉnh/Thành phố không hợp lệ.", 400, "VALIDATION_ERROR");
            return _repo.GetWardsByProvince2025Async(provinceId, ct);
        }
        public Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default) => _repo.GetDepartmentsAsync(ct);
        public Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default) => _repo.GetPositionsAsync(ct);
    }
}
