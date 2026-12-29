// Thêm mới: Thực thể liên hệ nhân sự ánh xạ bảng [EmployeeContact].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeContact", Schema = "dbo")]
    public sealed class En_EmployeeContact : In_EmployeeContact
    {
        [SqlKey]
        [SqlIdentity]
        public int ContactId { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [StringLength(20)]
        public string? PersonalPhone { get; set; }

        [StringLength(20)]
        public string? WorkPhone { get; set; }

        [EmailAddress(ErrorMessage = "{0} không đúng định dạng email.")]
        [StringLength(150)]
        [Display(Name = "Email cá nhân")]
        public string? PersonalEmail { get; set; }

        [EmailAddress(ErrorMessage = "{0} không đúng định dạng email.")]
        [StringLength(150)]
        [Display(Name = "Email công việc")]
        public string? WorkEmail { get; set; }

        [StringLength(100)]
        public string? EmergencyContactName { get; set; }

        [StringLength(50)]
        public string? EmergencyRelationship { get; set; }

        [StringLength(20)]
        public string? EmergencyPhone { get; set; }

        public bool IsPrimary { get; set; } = true;
        public string? UpdateBy { get; set; }
        public DateTime? UpdateTime { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
