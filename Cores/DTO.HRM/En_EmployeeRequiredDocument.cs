// Thêm mới: Thực thể giấy tờ hẹn nộp của nhân sự ánh xạ bảng [EmployeeRequiredDocument] (A6).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeRequiredDocument", Schema = "dbo", ViewName = "vw_EmployeeRequiredDocumentDetail")]
    public sealed class En_EmployeeRequiredDocument : En_TenantEntity<int>, In_EmployeeRequiredDocument
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string DocumentType { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DocumentName { get; set; } = string.Empty;

        public bool IsMandatory { get; set; } = true;
        public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
        public DateTime? SubmittedDate { get; set; }

        [RegularExpression("^(Pending|Submitted|Verified|Overdue|Waived)$")]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? FileUrl { get; set; }

        [StringLength(50)]
        public string? VerifiedBy { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
