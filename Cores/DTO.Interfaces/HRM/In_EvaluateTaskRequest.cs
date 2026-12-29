// Thêm mới: Interface yêu cầu chấm điểm KPI công việc TodoTask.
namespace DTO.Interfaces.HRM
{
    public interface In_EvaluateTaskRequest
    {
        decimal Score10 { get; set; }
        string EvaluatedByEmployeeId { get; set; }
        string? EvaluationComment { get; set; }
    }
}
