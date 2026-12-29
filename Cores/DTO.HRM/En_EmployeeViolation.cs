// Thêm mới: Thực thể vi phạm nhân sự ánh xạ bảng [EmployeeViolation] và View [vw_EmployeeViolationDetail].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeViolation", Schema = "dbo", ViewName = "vw_EmployeeViolationDetail")]
    public sealed class En_EmployeeViolation : En_TenantEntity<int>, In_EmployeeViolation
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string IdViolationType { get; set; } = string.Empty;

        public DateTime ViolationDate { get; set; } = DateTime.Today;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? EvidenceUrl { get; set; }

        [Range(0, double.MaxValue)]
        public decimal PenaltyAmount { get; set; }

        [Range(0, 100)]
        public decimal KpiPenaltyPoints { get; set; }

        [StringLength(20)]
        public string ApprovalStatus { get; set; } = "Pending";

        [StringLength(50)]
        public string? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }
    }
}
