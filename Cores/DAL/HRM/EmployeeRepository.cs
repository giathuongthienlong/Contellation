// Thêm mới: Repository tầng DAL cho phân hệ 1 (Nhân sự, địa chỉ chuẩn hóa 3 cấp VN, phòng ban và chức vụ).
using System.Data;
using DTO.HRM;

namespace DAL.HRM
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

    public sealed class EmployeeRepository : In_EmployeeRepository
    {
        private readonly In_HrmDbContext _db;

        public EmployeeRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<EmployeeProfileDto>> GetEmployeeProfilesAsync(string? departmentId = null, string? keyword = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_EmployeeProfile]
WHERE (@DepartmentId IS NULL OR [IdDepartment] = @DepartmentId)
  AND (@Keyword IS NULL OR [DisplayName] LIKE @Keyword OR [IdEmployee] LIKE @Keyword)
ORDER BY [IdEmployee] ASC;";

            string? likeKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { DepartmentId = departmentId, Keyword = likeKeyword }, ct).ConfigureAwait(false);
            List<EmployeeProfileDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) list.Add(MapProfile(r));
            return list;
        }

        public async Task<EmployeeProfileDto?> GetEmployeeProfileByIdAsync(string employeeId, CancellationToken ct = default)
        {
            const string sql = "SELECT TOP 1 * FROM [dbo].[vw_EmployeeProfile] WHERE [IdEmployee] = @IdEmployee;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { IdEmployee = employeeId }, ct).ConfigureAwait(false);
            return dt.Rows.Count == 0 ? null : MapProfile(dt.Rows[0]);
        }

        public async Task CreateEmployeeAsync(CreateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[EmployeeInformation]
    ([Id], [DisplayName], [Birthday], [Gender], [CitizenId], [TaxCode], [SocialInsuranceNo], [DependentCount],
     [IdDepartment], [IdPosition], [IdLevelSalary], [DirectManagerId], [HireDate], [EmploymentStatus], [UpdateBy])
VALUES
    (@Id, @DisplayName, @Birthday, @Gender, @CitizenId, @TaxCode, @SocialInsuranceNo, @DependentCount,
     @IdDepartment, @IdPosition, @IdLevelSalary, @DirectManagerId, @HireDate, @EmploymentStatus, @UpdateBy);";

            await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                request.Id,
                request.DisplayName,
                request.Birthday,
                request.Gender,
                request.CitizenId,
                request.TaxCode,
                request.SocialInsuranceNo,
                request.DependentCount,
                request.IdDepartment,
                request.IdPosition,
                request.IdLevelSalary,
                request.DirectManagerId,
                request.HireDate,
                request.EmploymentStatus,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<int> UpdateEmployeeAsync(string employeeId, UpdateEmployeeRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
UPDATE [dbo].[EmployeeInformation]
SET [DisplayName] = @DisplayName, [Birthday] = @Birthday, [Gender] = @Gender,
    [CitizenId] = @CitizenId, [TaxCode] = @TaxCode, [SocialInsuranceNo] = @SocialInsuranceNo,
    [DependentCount] = @DependentCount, [IdDepartment] = @IdDepartment, [IdPosition] = @IdPosition,
    [IdLevelSalary] = @IdLevelSalary, [DirectManagerId] = @DirectManagerId,
    [EmploymentStatus] = @EmploymentStatus, [UpdateTime] = GETDATE(), [UpdateBy] = @UpdateBy
WHERE [Id] = @Id AND [IsDeleted] = 0;";

            return await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                Id = employeeId,
                request.DisplayName,
                request.Birthday,
                request.Gender,
                request.CitizenId,
                request.TaxCode,
                request.SocialInsuranceNo,
                request.DependentCount,
                request.IdDepartment,
                request.IdPosition,
                request.IdLevelSalary,
                request.DirectManagerId,
                request.EmploymentStatus,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<int> SoftDeleteEmployeeAsync(string employeeId, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = "UPDATE [dbo].[EmployeeInformation] SET [IsDeleted] = 1, [UpdateTime] = GETDATE(), [UpdateBy] = @UpdateBy WHERE [Id] = @Id AND [IsDeleted] = 0;";
            return await _db.HrmDb.ExecuteNonQueryAsync(sql, new { Id = employeeId, UpdateBy = updatedBy }, ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeAddressDto>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default)
        {
            const string sql = "SELECT * FROM [dbo].[vw_EmployeeAddressDetail] WHERE [IdEmployee] = @IdEmployee ORDER BY [IsPrimary] DESC, [AddressId] ASC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { IdEmployee = employeeId }, ct).ConfigureAwait(false);
            List<EmployeeAddressDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new EmployeeAddressDto
                {
                    AddressId = HrmDataMapper.GetInt(r, "AddressId"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    AddressType = HrmDataMapper.GetString(r, "AddressType"),
                    AddressTypeName = HrmDataMapper.GetString(r, "AddressTypeName"),
                    StreetAddress = HrmDataMapper.GetString(r, "StreetAddress"),
                    WardId = HrmDataMapper.GetInt(r, "WardId"),
                    WardName = HrmDataMapper.GetString(r, "WardName"),
                    DistrictId = HrmDataMapper.GetInt(r, "DistrictId"),
                    DistrictName = HrmDataMapper.GetString(r, "DistrictName"),
                    ProvinceId = HrmDataMapper.GetInt(r, "ProvinceId"),
                    ProvinceName = HrmDataMapper.GetString(r, "ProvinceName"),
                    FullAddress = HrmDataMapper.GetString(r, "FullAddress"),
                    IsPrimary = HrmDataMapper.GetBool(r, "IsPrimary")
                });
            }
            return list;
        }

        public async Task<int> AddEmployeeAddressAsync(string employeeId, CreateEmployeeAddressRequestDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[EmployeeAddress] ([IdEmployee], [AddressType], [WardId], [StreetAddress], [IsPrimary])
OUTPUT INSERTED.[AddressId]
VALUES (@IdEmployee, @AddressType, @WardId, @StreetAddress, @IsPrimary);";

            return await _db.HrmDb.ExecuteScalarAsync<int>(sql, new
            {
                IdEmployee = employeeId,
                request.AddressType,
                request.WardId,
                request.StreetAddress,
                request.IsPrimary
            }, ct).ConfigureAwait(false);
        }

        public async Task<int> UpsertEmployeeContactAsync(EmployeeContactDto request, string? updatedBy, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[EmployeeContact]
    ([IdEmployee], [PersonalPhone], [WorkPhone], [PersonalEmail], [WorkEmail],
     [EmergencyContactName], [EmergencyRelationship], [EmergencyPhone], [IsPrimary], [UpdateBy])
OUTPUT INSERTED.[ContactId]
VALUES
    (@IdEmployee, @PersonalPhone, @WorkPhone, @PersonalEmail, @WorkEmail,
     @EmergencyContactName, @EmergencyRelationship, @EmergencyPhone, @IsPrimary, @UpdateBy);";

            return await _db.HrmDb.ExecuteScalarAsync<int>(sql, new
            {
                request.IdEmployee,
                request.PersonalPhone,
                request.WorkPhone,
                request.PersonalEmail,
                request.WorkEmail,
                request.EmergencyContactName,
                request.EmergencyRelationship,
                request.EmergencyPhone,
                request.IsPrimary,
                UpdateBy = updatedBy
            }, ct).ConfigureAwait(false);
        }

        public async Task<List<VnProvinceDto>> GetProvincesAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [Id], [Code], [Name], [AdministrativeType] FROM [dbo].[VnProvince] ORDER BY [Code] ASC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<VnProvinceDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new VnProvinceDto
                {
                    Id = HrmDataMapper.GetInt(r, "Id"),
                    Code = HrmDataMapper.GetString(r, "Code"),
                    Name = HrmDataMapper.GetString(r, "Name"),
                    AdministrativeType = HrmDataMapper.GetString(r, "AdministrativeType")
                });
            }
            return list;
        }

        public async Task<List<VnDistrictDto>> GetDistrictsByProvinceAsync(int provinceId, CancellationToken ct = default)
        {
            const string sql = "SELECT [Id], [ProvinceId], [Code], [Name] FROM [dbo].[VnDistrict] WHERE [ProvinceId] = @ProvinceId ORDER BY [Code] ASC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { ProvinceId = provinceId }, ct).ConfigureAwait(false);
            List<VnDistrictDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new VnDistrictDto
                {
                    Id = HrmDataMapper.GetInt(r, "Id"),
                    ProvinceId = HrmDataMapper.GetInt(r, "ProvinceId"),
                    Code = HrmDataMapper.GetString(r, "Code"),
                    Name = HrmDataMapper.GetString(r, "Name")
                });
            }
            return list;
        }

        public async Task<List<VnWardDto>> GetWardsByDistrictAsync(int districtId, CancellationToken ct = default)
        {
            const string sql = "SELECT [Id], [DistrictId], [Code], [Name] FROM [dbo].[VnWard] WHERE [DistrictId] = @DistrictId ORDER BY [Code] ASC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { DistrictId = districtId }, ct).ConfigureAwait(false);
            List<VnWardDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new VnWardDto
                {
                    Id = HrmDataMapper.GetInt(r, "Id"),
                    DistrictId = HrmDataMapper.GetInt(r, "DistrictId"),
                    Code = HrmDataMapper.GetString(r, "Code"),
                    Name = HrmDataMapper.GetString(r, "Name")
                });
            }
            return list;
        }

        public async Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [Id], [DepartmentCode], [DisplayName], [ParentDepartmentId], [HierarchyLevel], [ManagerEmployeeId] FROM [dbo].[Department] WHERE ISNULL([IsDeleted], 0) = 0 ORDER BY [HierarchyLevel], [Id];";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<DepartmentDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new DepartmentDto
                {
                    Id = HrmDataMapper.GetString(r, "Id"),
                    DepartmentCode = HrmDataMapper.GetNullableString(r, "DepartmentCode"),
                    DisplayName = HrmDataMapper.GetString(r, "DisplayName"),
                    ParentDepartmentId = HrmDataMapper.GetNullableString(r, "ParentDepartmentId"),
                    HierarchyLevel = HrmDataMapper.GetByte(r, "HierarchyLevel"),
                    ManagerEmployeeId = HrmDataMapper.GetNullableString(r, "ManagerEmployeeId")
                });
            }
            return list;
        }

        public async Task<List<CompanyPositionDto>> GetPositionsAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [Id], [DisplayName], [JobTitle], [HierarchyLevel], [ParentPositionId] FROM [dbo].[CompanyPosition] WHERE ISNULL([IsDeleted], 0) = 0 ORDER BY [HierarchyLevel], [Id];";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<CompanyPositionDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new CompanyPositionDto
                {
                    Id = HrmDataMapper.GetString(r, "Id"),
                    DisplayName = HrmDataMapper.GetString(r, "DisplayName"),
                    JobTitle = HrmDataMapper.GetNullableString(r, "JobTitle"),
                    HierarchyLevel = HrmDataMapper.GetByte(r, "HierarchyLevel"),
                    ParentPositionId = HrmDataMapper.GetNullableString(r, "ParentPositionId")
                });
            }
            return list;
        }

        private static EmployeeProfileDto MapProfile(DataRow r) => new()
        {
            IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
            UserId = HrmDataMapper.GetNullableGuid(r, "UserId"),
            DisplayName = HrmDataMapper.GetString(r, "DisplayName"),
            Birthday = HrmDataMapper.GetNullableDateTime(r, "Birthday"),
            Gender = HrmDataMapper.GetNullableBool(r, "Gender"),
            CitizenId = HrmDataMapper.GetNullableString(r, "CitizenId"),
            TaxCode = HrmDataMapper.GetNullableString(r, "TaxCode"),
            SocialInsuranceNo = HrmDataMapper.GetNullableString(r, "SocialInsuranceNo"),
            DependentCount = HrmDataMapper.GetInt(r, "DependentCount"),
            HireDate = HrmDataMapper.GetNullableDateTime(r, "HireDate"),
            EmploymentStatus = HrmDataMapper.GetString(r, "EmploymentStatus"),
            IdDepartment = HrmDataMapper.GetNullableString(r, "IdDepartment"),
            DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
            IdPosition = HrmDataMapper.GetNullableString(r, "IdPosition"),
            PositionName = HrmDataMapper.GetNullableString(r, "PositionName"),
            JobTitle = HrmDataMapper.GetNullableString(r, "JobTitle"),
            PositionLevel = HrmDataMapper.GetNullableByte(r, "PositionLevel"),
            IdLevelSalary = HrmDataMapper.GetNullableString(r, "IdLevelSalary"),
            LevelSalaryName = HrmDataMapper.GetNullableString(r, "LevelSalaryName"),
            DirectManagerId = HrmDataMapper.GetNullableString(r, "DirectManagerId"),
            DirectManagerName = HrmDataMapper.GetNullableString(r, "DirectManagerName"),
            PersonalPhone = HrmDataMapper.GetNullableString(r, "PersonalPhone"),
            WorkPhone = HrmDataMapper.GetNullableString(r, "WorkPhone"),
            PersonalEmail = HrmDataMapper.GetNullableString(r, "PersonalEmail"),
            WorkEmail = HrmDataMapper.GetNullableString(r, "WorkEmail"),
            PrimaryAddressType = HrmDataMapper.GetNullableString(r, "PrimaryAddressType"),
            PrimaryAddress = HrmDataMapper.GetNullableString(r, "PrimaryAddress")
        };
    }
}
