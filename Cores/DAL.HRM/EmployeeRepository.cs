// Thay đổi: Chuyển toàn bộ EmployeeRepository sang sử dụng bộ sinh truy vấn tự động In_SqlExecute (không viết tay SQL).
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeRepository : In_EmployeeRepository
    {
        private readonly In_HrmDbContext _db;

        public EmployeeRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_EmployeeProfile>> GetEmployeeProfilesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_EmployeeProfile.IdEmployee) };
            if (!string.IsNullOrWhiteSpace(departmentId))
                filter.Equals[nameof(En_EmployeeProfile.IdDepartment)] = departmentId.Trim();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filter.SearchKeyword = keyword.Trim();
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.IdEmployee));
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.DisplayName));
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.CitizenId));
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.WorkEmail));
                // Thêm mới: Bổ sung tìm kiếm theo số điện thoại cá nhân và cơ quan khớp với gợi ý ô tìm kiếm 02.1.
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.PersonalPhone));
                filter.SearchColumns.Add(nameof(En_EmployeeProfile.WorkPhone));
            }
            return _db.HrmDb.SelectAsync<In_EmployeeProfile, En_EmployeeProfile>(filter, ct);
        }

        public Task<In_EmployeeProfile?> GetEmployeeProfileByIdAsync(string employeeId, CancellationToken ct = default)
            => _db.HrmDb.SelectByIdAsync<In_EmployeeProfile, En_EmployeeProfile>(employeeId, useView: true, ct: ct);

        // Thêm mới: Đọc CompanyId của nhân viên (đã lọc theo phạm vi đọc của request) để kiểm tra quyền trên địa chỉ/liên hệ.
        public async Task<string?> GetEmployeeCompanyIdAsync(string employeeId, CancellationToken ct = default)
        {
            En_EmployeeProfile? profile = await _db.HrmDb.SelectByIdAsync<En_EmployeeProfile>(employeeId, useView: true, ct: ct).ConfigureAwait(false);
            return profile?.CompanyId;
        }

        public Task CreateEmployeeAsync(In_CreateEmployeeRequest request, string? updatedBy, CancellationToken ct = default)
        {
            En_CreateEmployeeRequest entity = request is En_CreateEmployeeRequest c ? c : ObjectMapper.MapObjectToClass<En_CreateEmployeeRequest>(request);
            entity.UpdateBy = updatedBy;
            entity.UpdateTime = DateTime.Now;
            entity.IsDeleted = false;
            return _db.HrmDb.InsertAsync(entity, ct);
        }

        public async Task<int> UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, string? updatedBy, CancellationToken ct = default)
        {
            En_CreateEmployeeRequest entity = ObjectMapper.MapObjectToClass<En_CreateEmployeeRequest>(request);
            entity.Id = employeeId;
            entity.UpdateBy = updatedBy;
            entity.UpdateTime = DateTime.Now;
            return await _db.HrmDb.UpdateAsync(entity, ct: ct).ConfigureAwait(false);
        }

        public Task<int> SoftDeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default)
            => _db.HrmDb.SoftDeleteAsync<En_CreateEmployeeRequest>(employeeId, updatedBy, ct: ct);

        public Task<List<In_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_EmployeeAddress.AddressId) };
            filter.Equals[nameof(En_EmployeeAddress.IdEmployee)] = employeeId;
            // Sửa: Lọc theo CompanyId của nhân viên trên View để không lộ địa chỉ của công ty khác.
            return _db.HrmDb.SelectAsync<In_EmployeeAddress, En_EmployeeAddress>(filter, ct);
        }

        public async Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default)
        {
            // Sửa: Lưu địa chỉ mới vào Ward2025Id; vẫn hỗ trợ WardId cho client cũ.
#pragma warning disable CS0618 // Giữ tương thích với tham chiếu địa chỉ cũ.
            var entity = new En_EmployeeAddress
            {
                IdEmployee = employeeId,
                AddressType = request.AddressType,
                WardId = request.WardId is null or 0 ? null : request.WardId, // Sửa: Ghi NULL cho địa chỉ mới.
                Ward2025Id = request.Ward2025Id,
                StreetAddress = request.StreetAddress,
                IsPrimary = request.IsPrimary
            };
#pragma warning restore CS0618
            return await _db.HrmDb.InsertAndGetIdentityAsync<En_EmployeeAddress, int>(entity, ct).ConfigureAwait(false);
        }

        // Thêm mới: Truy vấn tự động danh sách liên hệ của nhân sự qua In_SqlExecute (không viết tay SQL).
        public Task<List<In_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_EmployeeContact.IsPrimary), OrderDescending = true };
            filter.Equals[nameof(En_EmployeeContact.IdEmployee)] = employeeId;
            return _db.HrmDb.SelectAsync<In_EmployeeContact, En_EmployeeContact>(filter, ct);
        }

        public async Task<int> UpsertEmployeeContactAsync(In_EmployeeContact request, string? updatedBy, CancellationToken ct = default)
        {
            En_EmployeeContact entity = request is En_EmployeeContact c ? c : ObjectMapper.MapObjectToClass<En_EmployeeContact>(request);
            entity.UpdateBy = updatedBy;
            entity.UpdateTime = DateTime.Now;

            var filter = new SqlQueryFilter();
            filter.Equals[nameof(En_EmployeeContact.IdEmployee)] = entity.IdEmployee;
            filter.Equals[nameof(En_EmployeeContact.IsPrimary)] = true;
            List<En_EmployeeContact> existing = await _db.HrmDb.SelectAsync<En_EmployeeContact>(filter, ct).ConfigureAwait(false);
            if (existing.Count > 0)
            {
                entity.ContactId = existing[0].ContactId;
                await _db.HrmDb.UpdateAsync(entity, ct: ct).ConfigureAwait(false);
                return entity.ContactId;
            }
            return await _db.HrmDb.InsertAndGetIdentityAsync<En_EmployeeContact, int>(entity, ct).ConfigureAwait(false);
        }

        // Sửa: Giữ truy vấn danh mục cũ để tương thích với địa chỉ trước 01/07/2025.
        [System.Obsolete("Dùng GetProvinces2025Async để lấy 34 Tỉnh/Thành phố mới.")]
        public Task<List<In_VnProvince>> GetProvincesAsync(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_VnProvince, En_VnProvince>(new SqlQueryFilter { OrderBy = nameof(En_VnProvince.Name) }, ct);

        // Sửa: Giữ truy vấn danh mục cũ để tương thích với địa chỉ trước 01/07/2025.
        [System.Obsolete("Địa giới từ 01/07/2025 không còn cấp Quận/Huyện; dùng GetWardsByProvince2025Async.")]
        public Task<List<In_VnDistrict>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_VnDistrict.Name) };
            filter.Equals[nameof(En_VnDistrict.ProvinceId)] = provinceId;
            return _db.HrmDb.SelectAsync<In_VnDistrict, En_VnDistrict>(filter, ct);
        }

        // Sửa: Giữ truy vấn danh mục cũ để tương thích với địa chỉ trước 01/07/2025.
        [System.Obsolete("Dùng GetWardsByProvince2025Async để lấy Phường/Xã theo Tỉnh/Thành phố mới.")]
        public Task<List<In_VnWard>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_VnWard.Name) };
            filter.Equals[nameof(En_VnWard.DistrictId)] = districtId;
            return _db.HrmDb.SelectAsync<In_VnWard, En_VnWard>(filter, ct);
        }

        // Thêm mới: Truy vấn danh mục 2 cấp bằng bộ sinh truy vấn In_SqlExecute.
        /// <inheritdoc />
        public Task<List<In_VnProvince2025>> GetProvinces2025Async(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_VnProvince2025, En_VnProvince2025>(new SqlQueryFilter { OrderBy = nameof(En_VnProvince2025.Code) }, ct);

        /// <inheritdoc />
        public Task<List<In_VnWard2025>> GetWardsByProvince2025Async(int provinceId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_VnWard2025.Name) };
            filter.Equals[nameof(En_VnWard2025.ProvinceId)] = provinceId;
            return _db.HrmDb.SelectAsync<In_VnWard2025, En_VnWard2025>(filter, ct);
        }

        /// <inheritdoc />
        public async Task<bool> WardExistsAsync(int wardId, bool legacy, CancellationToken ct = default)
        {
            if (legacy)
                return await _db.HrmDb.SelectByIdAsync<En_VnWard>(wardId, ct: ct).ConfigureAwait(false) is not null;
            return await _db.HrmDb.SelectByIdAsync<En_VnWard2025>(wardId, ct: ct).ConfigureAwait(false) is not null;
        }

        public Task<List<In_Department>> GetDepartmentsAsync(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_Department, En_Department>(new SqlQueryFilter { OrderBy = nameof(En_Department.HierarchyLevel) }, ct);

        public Task<List<In_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_CompanyPosition, En_CompanyPosition>(new SqlQueryFilter { OrderBy = nameof(En_CompanyPosition.HierarchyLevel) }, ct);
    }
}
