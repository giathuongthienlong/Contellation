using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_TodoTaskRepository
    {
        Task<List<TodoTaskDto>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default);
        Task<TodoTaskDto?> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default);
        Task<Guid> CreateTaskAsync(CreateTodoTaskRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task TransitionStageAsync(Guid taskId, string currentStatus, UpdateTaskStageRequestDto request, CancellationToken ct = default);
        Task EvaluateTaskAsync(Guid taskId, EvaluateTaskRequestDto request, CancellationToken ct = default);
        Task<long> AddCommentAsync(Guid taskId, TodoTaskCommentDto request, CancellationToken ct = default);
    }
}
