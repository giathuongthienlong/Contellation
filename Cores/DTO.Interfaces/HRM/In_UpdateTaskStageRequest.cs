// Thêm mới: Interface yêu cầu chuyển trạng thái công việc TodoTask.
namespace DTO.Interfaces.HRM
{
    public interface In_UpdateTaskStageRequest
    {
        string TargetStatus { get; set; }
        string ChangedByEmployeeId { get; set; }
        string? TesterEmployeeId { get; set; }
        string? TestResult { get; set; }
        string? Note { get; set; }
    }
}
