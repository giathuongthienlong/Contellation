// Thêm mới: Các DTO cho phân hệ 1 (Quản lý nhân sự, phòng ban, chức vụ và danh mục hành chính 3 cấp Việt Nam).
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    /// <summary>Hồ sơ nhân sự tổng hợp đọc từ [vw_EmployeeProfile].</summary>
    public sealed class EmployeeProfileDto
    {
        public string IdEmployee { get; set; } = string.Empty;
        public Guid? UserId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DateTime? Birthday { get; set; }
        public bool? Gender { get; set; }
        public string? CitizenId { get; set; }
        public string? TaxCode { get; set; }
        public string? SocialInsuranceNo { get; set; }
        public int DependentCount { get; set; }
        public DateTime? HireDate { get; set; }
        public string EmploymentStatus { get; set; } = "Active";
        public string? IdDepartment { get; set; }
        public string? DepartmentName { get; set; }
        public string? IdPosition { get; set; }
        public string? PositionName { get; set; }
        public string? JobTitle { get; set; }
        public byte? PositionLevel { get; set; }
        public string? IdLevelSalary { get; set; }
        public string? LevelSalaryName { get; set; }
        public string? DirectManagerId { get; set; }
        public string? DirectManagerName { get; set; }
        public string? PersonalPhone { get; set; }
        public string? WorkPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? WorkEmail { get; set; }
        public string? PrimaryAddressType { get; set; }
        public string? PrimaryAddress { get; set; }
    }

    /// <summary>Yêu cầu thêm mới nhân sự vào [EmployeeInformation].</summary>
    public sealed class CreateEmployeeRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12, MinimumLength = 2, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [Display(Name = "Mã nhân viên")]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [Display(Name = "Họ và tên")]
        public string DisplayName { get; set; } = string.Empty;

        public DateTime? Birthday { get; set; }
        public bool? Gender { get; set; }

        [StringLength(20)]
        [Display(Name = "Số CCCD/CMND")]
        public string? CitizenId { get; set; }

        [StringLength(20)]
        [Display(Name = "Mã số thuế TNCN")]
        public string? TaxCode { get; set; }

        [StringLength(20)]
        [Display(Name = "Số sổ BHXH")]
        public string? SocialInsuranceNo { get; set; }

        [Range(0, 20, ErrorMessage = "{0} phải từ {1} đến {2}.")]
        [Display(Name = "Số người phụ thuộc")]
        public int DependentCount { get; set; }

        [StringLength(10)]
        public string? IdDepartment { get; set; }

        [StringLength(10)]
        public string? IdPosition { get; set; }

        [StringLength(10)]
        public string? IdLevelSalary { get; set; }

        [StringLength(12)]
        public string? DirectManagerId { get; set; }

        public DateTime? HireDate { get; set; }

        [RegularExpression("^(Probation|Active|OnLeave|Resigned)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Trạng thái làm việc")]
        public string EmploymentStatus { get; set; } = "Active";
    }

    /// <summary>Yêu cầu cập nhật thông tin nhân sự.</summary>
    public sealed class UpdateEmployeeRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(100, MinimumLength = 2)]
        [Display(Name = "Họ và tên")]
        public string DisplayName { get; set; } = string.Empty;

        public DateTime? Birthday { get; set; }
        public bool? Gender { get; set; }
        [StringLength(20)] public string? CitizenId { get; set; }
        [StringLength(20)] public string? TaxCode { get; set; }
        [StringLength(20)] public string? SocialInsuranceNo { get; set; }
        [Range(0, 20)] public int DependentCount { get; set; }
        [StringLength(10)] public string? IdDepartment { get; set; }
        [StringLength(10)] public string? IdPosition { get; set; }
        [StringLength(10)] public string? IdLevelSalary { get; set; }
        [StringLength(12)] public string? DirectManagerId { get; set; }

        [RegularExpression("^(Probation|Active|OnLeave|Resigned)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Trạng thái làm việc")]
        public string EmploymentStatus { get; set; } = "Active";
    }

    /// <summary>Thông tin địa chỉ đầy đủ đọc từ [vw_EmployeeAddressDetail].</summary>
    public sealed class EmployeeAddressDto
    {
        public int AddressId { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string AddressType { get; set; } = "Permanent";
        public string AddressTypeName { get; set; } = string.Empty;
        public string StreetAddress { get; set; } = string.Empty;
        public int WardId { get; set; }
        public string WardName { get; set; } = string.Empty;
        public int DistrictId { get; set; }
        public string DistrictName { get; set; } = string.Empty;
        public int ProvinceId { get; set; }
        public string ProvinceName { get; set; } = string.Empty;
        public string FullAddress { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }

    /// <summary>Yêu cầu thêm địa chỉ nhân sự (chỉ cần [WardId] chuẩn hóa, không nhập tay Tỉnh/Quận/Phường).</summary>
    public sealed class CreateEmployeeAddressRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(Permanent|Temporary|Hometown)$", ErrorMessage = "{0} phải là Permanent, Temporary hoặc Hometown.")]
        [Display(Name = "Loại địa chỉ")]
        public string AddressType { get; set; } = "Permanent";

        [Range(1, int.MaxValue, ErrorMessage = "{0} phải là mã Phường/Xã hợp lệ.")]
        [Display(Name = "Mã Phường/Xã")]
        public int WardId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(250, MinimumLength = 2)]
        [Display(Name = "Số nhà, tên đường")]
        public string StreetAddress { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }
    }

    public sealed class VnProvinceDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string AdministrativeType { get; set; } = string.Empty;
    }

    public sealed class VnDistrictDto
    {
        public int Id { get; set; }
        public int ProvinceId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public sealed class VnWardDto
    {
        public int Id { get; set; }
        public int DistrictId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public sealed class DepartmentDto
    {
        public string Id { get; set; } = string.Empty;
        public string? DepartmentCode { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string? ParentDepartmentId { get; set; }
        public byte HierarchyLevel { get; set; } = 1;
        public string? ManagerEmployeeId { get; set; }
    }

    public sealed class CompanyPositionDto
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }
        public byte HierarchyLevel { get; set; } = 5;
        public string? ParentPositionId { get; set; }
    }

    public sealed class EmployeeContactDto
    {
        public int ContactId { get; set; }
        [Required] [StringLength(12)] public string IdEmployee { get; set; } = string.Empty;
        [StringLength(20)] public string? PersonalPhone { get; set; }
        [StringLength(20)] public string? WorkPhone { get; set; }
        [EmailAddress] [StringLength(150)] public string? PersonalEmail { get; set; }
        [EmailAddress] [StringLength(150)] public string? WorkEmail { get; set; }
        [StringLength(100)] public string? EmergencyContactName { get; set; }
        [StringLength(50)] public string? EmergencyRelationship { get; set; }
        [StringLength(20)] public string? EmergencyPhone { get; set; }
        public bool IsPrimary { get; set; } = true;
    }

    public sealed class EducationDto
    {
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string? CollegenName { get; set; }
        public string? Major { get; set; }
        public string? DegreeLevel { get; set; }
        public string? Grade { get; set; }
        public short? GraduationYear { get; set; }
    }

    public sealed class CertificateDto
    {
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? CertificateCode { get; set; }
        public string? Provider { get; set; }
        public string? ScoreOrRank { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public sealed class WorkHistoryDto
    {
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string? Postition { get; set; }
        public string? CompaynyName { get; set; }
        public string? JobDescription { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
