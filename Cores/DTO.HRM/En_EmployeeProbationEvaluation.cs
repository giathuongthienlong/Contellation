// Thêm mới: Thực thể đánh giá thử việc nhân sự ánh xạ bảng [EmployeeProbationEvaluation] (A6).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeProbationEvaluation", Schema = "dbo", ViewName = "vw_EmployeeProbationEvaluationDetail")]
    public sealed class En_EmployeeProbationEvaluation : En_TenantEntity<int>, In_EmployeeProbationEvaluation
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(12)]
        public string EvaluatorId { get; set; } = string.Empty;

        public DateTime ProbationStartDate { get; set; }
        public DateTime ProbationEndDate { get; set; }
        public DateTime EvaluationDate { get; set; } = DateTime.Today;

        [Range(0, 100)]
        public decimal SkillScore { get; set; }

        [Range(0, 100)]
        public decimal AttitudeScore { get; set; }

        [Range(0, 100)]
        public decimal CultureFitScore { get; set; }

        [Range(0, 100)]
        public decimal OverallScore { get; set; }

        [RegularExpression("^(Pending|Passed|Extended|Failed)$")]
        public string Result { get; set; } = "Pending";

        [StringLength(1000)]
        public string? Comments { get; set; }

        [StringLength(50)]
        public string? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }
    }
}
