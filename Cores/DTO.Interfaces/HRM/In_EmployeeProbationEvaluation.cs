// Thêm mới: Interface đánh giá thử việc nhân sự (A6).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeProbationEvaluation : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string EvaluatorId { get; set; }
        DateTime ProbationStartDate { get; set; }
        DateTime ProbationEndDate { get; set; }
        DateTime EvaluationDate { get; set; }
        decimal SkillScore { get; set; }
        decimal AttitudeScore { get; set; }
        decimal CultureFitScore { get; set; }
        decimal OverallScore { get; set; }
        string Result { get; set; }
        string? Comments { get; set; }
        string? ApprovedBy { get; set; }
        DateTime? ApprovedAt { get; set; }
    }
}
