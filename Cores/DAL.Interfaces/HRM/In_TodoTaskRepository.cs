// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_TodoTaskRepository
    {
        Task<List<In_TodoTask>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default);
        Task<In_TodoTask?> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default);
        Task<Guid> CreateTaskAsync(In_TodoTaskCore request, string? updatedBy, CancellationToken ct = default);
        Task TransitionStageAsync(Guid taskId, string currentStatus, In_UpdateTaskStageRequest request, CancellationToken ct = default);
        Task EvaluateTaskAsync(Guid taskId, In_EvaluateTaskRequest request, CancellationToken ct = default);
        Task<long> AddCommentAsync(Guid taskId, In_TodoTaskComment request, CancellationToken ct = default);
        // Thêm mới: Lấy danh sách bình luận và lịch sử chuyển bước của một nhiệm vụ cho hộp thoại chi tiết 04.1.
        Task<List<In_TodoTaskComment>> GetCommentsAsync(Guid taskId, CancellationToken ct = default);
        Task<List<In_TodoTaskHistory>> GetHistoryAsync(Guid taskId, CancellationToken ct = default);
    }
}
