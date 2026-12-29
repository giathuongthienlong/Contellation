// Thêm mới: Interface thông tin cốt lõi của nhân sự (lớp nền cho cập nhật, tạo mới và hồ sơ chi tiết, tránh trùng lặp thuộc tính).
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeCore
    {
        string DisplayName { get; set; }
        DateTime? Birthday { get; set; }
        bool? Gender { get; set; }
        string? CitizenId { get; set; }
        string? TaxCode { get; set; }
        string? SocialInsuranceNo { get; set; }
        int DependentCount { get; set; }
        string? IdDepartment { get; set; }
        string? IdPosition { get; set; }
        string? IdLevelSalary { get; set; }
        string? DirectManagerId { get; set; }
        string EmploymentStatus { get; set; }
    }
}
