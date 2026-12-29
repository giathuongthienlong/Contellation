// Thêm mới: Interface công việc TodoTask đầy đủ kế thừa In_TodoTaskCore ánh xạ từ [vw_TodoTaskDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_TodoTask : In_TodoTaskCore
    {
        Guid TaskId { get; set; }
        string? ParentTaskCode { get; set; }
        string Status { get; set; }
        string StatusName { get; set; }
        string? AssignedByName { get; set; }
        string? AssignedToName { get; set; }
        string? AssignedDepartmentName { get; set; }
        string? TesterEmployeeId { get; set; }
        string? TesterName { get; set; }
        DateTime? TestedAt { get; set; }
        string? TestResult { get; set; }
        decimal? Score10 { get; set; }
        decimal? StarRating { get; set; }
        string? EvaluatedByEmployeeId { get; set; }
        string? EvaluatedByName { get; set; }
        DateTime? EvaluatedAt { get; set; }
        string? EvaluationComment { get; set; }
        DateTime? CompletedAt { get; set; }
        bool IsLate { get; set; }
    }
}
