// Thêm mới: Thực thể quan hệ gia đình nhân sự ánh xạ bảng [EmployeeFamily] (A6).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeFamily", Schema = "dbo", ViewName = "vw_EmployeeFamilyDetail")]
    public sealed class En_EmployeeFamily : En_TenantEntity<int>, In_EmployeeFamily
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Relationship { get; set; } = string.Empty;

        public DateTime? DateOfBirth { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(20)]
        public string? CitizenId { get; set; }

        [StringLength(100)]
        public string? Occupation { get; set; }

        public bool IsDependent { get; set; }
        public bool IsEmergencyContact { get; set; }

        [StringLength(250)]
        public string? Address { get; set; }
    }
}
