// Thêm mới: Thực thể khiếu nại vi phạm ánh xạ bảng [EmployeeViolationAppeal] (A1).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeViolationAppeal", Schema = "dbo", ViewName = "vw_EmployeeViolationAppealDetail")]
    public sealed class En_EmployeeViolationAppeal : En_TenantEntity<int>, In_EmployeeViolationAppeal
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int ViolationId { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string AppealReason { get; set; } = string.Empty;

        [StringLength(500)]
        public string? EvidenceUrl { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Submitted";

        [StringLength(50)]
        public string? ReviewedBy { get; set; }

        public DateTime? ReviewedAt { get; set; }

        [StringLength(1000)]
        public string? ResolutionNote { get; set; }

        [Range(0, double.MaxValue)]
        public decimal? AdjustedPenaltyAmount { get; set; }

        [Range(0, 100)]
        public decimal? AdjustedKpiPoints { get; set; }
    }
}
