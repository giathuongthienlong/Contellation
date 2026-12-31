// Thay đổi: Chuyển toàn bộ TodoTaskRepository sang sử dụng bộ sinh truy vấn tự động In_SqlExecute (không viết tay SQL).
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class TodoTaskRepository : In_TodoTaskRepository
    {
        private readonly In_HrmDbContext _db;

        public TodoTaskRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_TodoTask>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_TodoTask.DueDate) };
            if (!string.IsNullOrWhiteSpace(assignedToId))
                filter.Equals[nameof(En_TodoTask.AssignedToEmployeeId)] = assignedToId.Trim();
            if (!string.IsNullOrWhiteSpace(departmentId))
                filter.Equals[nameof(En_TodoTask.AssignedDepartmentId)] = departmentId.Trim();
            if (!string.IsNullOrWhiteSpace(status))
                filter.Equals[nameof(En_TodoTask.Status)] = status.Trim();
            return _db.HrmDb.SelectAsync<In_TodoTask, En_TodoTask>(filter, ct);
        }

        public Task<In_TodoTask?> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default)
            => _db.HrmDb.SelectByIdAsync<In_TodoTask, En_TodoTask>(taskId, useView: true, ct: ct);

        public async Task<Guid> CreateTaskAsync(In_TodoTaskCore request, string? updatedBy, CancellationToken ct = default)
        {
            Guid id = Guid.NewGuid();
            En_TodoTask entity = ObjectMapper.MapObjectToClass<En_TodoTask>(request);
            entity.TaskId = id;
            entity.Status = "Assigned"; // Sửa: Dùng trạng thái ban đầu hợp lệ theo ràng buộc CK_TodoTask_Status.
            entity.UpdateBy = updatedBy;
            entity.UpdateTime = DateTime.Now;
            entity.IsDeleted = false;
            await _db.HrmDb.InsertAsync(entity, ct).ConfigureAwait(false);
            return id;
        }

        public async Task TransitionStageAsync(Guid taskId, string currentStatus, In_UpdateTaskStageRequest request, CancellationToken ct = default)
        {
            En_TodoTask? task = await _db.HrmDb.SelectByIdAsync<En_TodoTask>(taskId, useView: false, ct: ct).ConfigureAwait(false);
            if (task is null) return;

            task.Status = request.TargetStatus;
            task.TesterEmployeeId = request.TesterEmployeeId ?? task.TesterEmployeeId;
            task.TestResult = request.TestResult ?? task.TestResult;
            if (!string.IsNullOrWhiteSpace(request.TestResult)) task.TestedAt = DateTime.Now;
            // Sửa: Ghi nhận thời điểm hoàn thành theo trạng thái Completed của SQL Server.
            if (string.Equals(request.TargetStatus, "Completed", StringComparison.OrdinalIgnoreCase)) task.CompletedAt = DateTime.Now;
            task.UpdateBy = request.ChangedByEmployeeId;
            task.UpdateTime = DateTime.Now;
            await _db.HrmDb.UpdateAsync(task, ct: ct).ConfigureAwait(false);

            var history = new En_TodoTaskHistory
            {
                TaskId = taskId,
                FromStatus = currentStatus,
                ToStatus = request.TargetStatus,
                ChangedByEmployeeId = request.ChangedByEmployeeId,
                Note = request.Note
            };
            await _db.HrmDb.InsertAsync(history, ct).ConfigureAwait(false);
        }

        public async Task EvaluateTaskAsync(Guid taskId, In_EvaluateTaskRequest request, CancellationToken ct = default)
        {
            En_TodoTask? task = await _db.HrmDb.SelectByIdAsync<En_TodoTask>(taskId, useView: false, ct: ct).ConfigureAwait(false);
            if (task is null) return;

            task.Score10 = request.Score10;
            task.StarRating = Math.Round(request.Score10 / 2m, 2);
            task.EvaluatedByEmployeeId = request.EvaluatedByEmployeeId;
            task.EvaluatedAt = DateTime.Now;
            task.EvaluationComment = request.EvaluationComment;
            task.Status = "Completed"; // Sửa: Ghi trạng thái hoàn thành hợp lệ theo ràng buộc CK_TodoTask_Status.
            task.CompletedAt ??= DateTime.Now;
            task.UpdateBy = request.EvaluatedByEmployeeId;
            task.UpdateTime = DateTime.Now;
            await _db.HrmDb.UpdateAsync(task, ct: ct).ConfigureAwait(false);
        }

        public Task<long> AddCommentAsync(Guid taskId, In_TodoTaskComment request, CancellationToken ct = default)
        {
            En_TodoTaskComment entity = request is En_TodoTaskComment c ? c : ObjectMapper.MapObjectToClass<En_TodoTaskComment>(request);
            entity.TaskId = taskId;
            entity.CreateTime = DateTime.Now;
            return _db.HrmDb.InsertAndGetIdentityAsync<En_TodoTaskComment, long>(entity, ct);
        }

        // Thêm mới: Đọc danh sách bình luận nhiệm vụ qua bộ sinh truy vấn In_SqlExecute.
        public Task<List<In_TodoTaskComment>> GetCommentsAsync(Guid taskId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_TodoTaskComment.CreateTime), OrderDescending = false };
            filter.Equals[nameof(En_TodoTaskComment.TaskId)] = taskId;
            return _db.HrmDb.SelectAsync<In_TodoTaskComment, En_TodoTaskComment>(filter, ct);
        }

        // Thêm mới: Đọc lịch sử chuyển bước nhiệm vụ qua bộ sinh truy vấn In_SqlExecute.
        public Task<List<In_TodoTaskHistory>> GetHistoryAsync(Guid taskId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_TodoTaskHistory.HistoryId), OrderDescending = true };
            filter.Equals[nameof(En_TodoTaskHistory.TaskId)] = taskId;
            return _db.HrmDb.SelectAsync<In_TodoTaskHistory, En_TodoTaskHistory>(filter, ct);
        }
    }
}
