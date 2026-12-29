// Thêm mới: Thực thể bằng chứng vi phạm ánh xạ bảng [EmployeeViolationEvidence] (A1).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeViolationEvidence", Schema = "dbo", ViewName = "vw_EmployeeViolationEvidenceDetail")]
    public sealed class En_EmployeeViolationEvidence : En_TenantEntity<int>, In_EmployeeViolationEvidence
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int ViolationId { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string FileUrl { get; set; } = string.Empty;

        [StringLength(50)]
        public string? FileType { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(50)]
        public string? UploadedBy { get; set; }
    }
}
