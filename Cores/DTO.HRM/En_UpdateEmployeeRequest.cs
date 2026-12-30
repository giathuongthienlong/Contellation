// Thêm mới: Thực thể cập nhật nhân sự (tách từ EmployeeDtos.cs, dùng làm lớp nền kế thừa cho En_CreateEmployeeRequest và En_EmployeeProfile).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeInformation", Schema = "dbo")]
    public class En_UpdateEmployeeRequest : In_UpdateEmployeeRequest
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string DisplayName { get; set; } = string.Empty;

        public DateTime? Birthday { get; set; }
        public bool? Gender { get; set; }

        [StringLength(20)]
        public string? CitizenId { get; set; }

        [StringLength(20)]
        public string? TaxCode { get; set; }

        [StringLength(20)]
        public string? SocialInsuranceNo { get; set; }

        [Range(0, 20)]
        public int DependentCount { get; set; }

        [StringLength(10)]
        public string? IdDepartment { get; set; }

        [StringLength(10)]
        public string? IdPosition { get; set; }

        [StringLength(10)]
        public string? IdLevelSalary { get; set; }

        [StringLength(12)]
        public string? DirectManagerId { get; set; }

        [RegularExpression("^(Probation|Active|OnLeave|Resigned)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Trạng thái làm việc")]
        public string EmploymentStatus { get; set; } = "Active";

        [StringLength(12)]
        public string? UpdateBy { get; set; }

        public DateTime? UpdateTime { get; set; }
    
        // Thêm mới: Cột CompanyId của bảng để bộ sinh truy vấn tự lọc theo phạm vi công ty của request và ép công ty khi thêm mới.
        [SqlTenantColumn]
        [StringLength(50)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
