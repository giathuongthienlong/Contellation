// Thêm mới: Repository tầng DAL cho phân hệ 3 (To-do Task theo cấp bậc/phòng ban, quy trình 3 bước + lịch sử + chấm điểm thang 10/5 sao).
using System.Data;
using DTO.HRM;

namespace DAL.HRM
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

    public sealed class TodoTaskRepository : In_TodoTaskRepository
    {
        private readonly In_HrmDbContext _db;

        public TodoTaskRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<TodoTaskDto>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_TodoTaskDetail]
WHERE (@AssignedToId IS NULL OR [AssignedToEmployeeId] = @AssignedToId)
  AND (@DepartmentId IS NULL OR [AssignedDepartmentId] = @DepartmentId)
  AND (@Status IS NULL OR [Status] = @Status)
ORDER BY [DueDate] ASC, [Priority] DESC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { AssignedToId = assignedToId, DepartmentId = departmentId, Status = status }, ct: ct).ConfigureAwait(false);
            List<TodoTaskDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) list.Add(MapTask(r));
            return list;
        }

        public async Task<TodoTaskDto?> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default)
        {
            const string sql = "SELECT TOP 1 * FROM [dbo].[vw_TodoTaskDetail] WHERE [TaskId] = @TaskId;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { TaskId = taskId }, ct: ct).ConfigureAwait(false);
            return dt.Rows.Count == 0 ? null : MapTask(dt.Rows[0]);
        }

        public async Task<Guid> CreateTaskAsync(CreateTodoTaskRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            Guid taskId = Guid.NewGuid();
            await _db.HrmDb.ExecuteInTransactionAsync(async tx =>
            {
                const string insertSql = @"
INSERT INTO [dbo].[TodoTask]
    ([TaskId], [TaskCode], [Title], [Description], [ParentTaskId], [AssignedByEmployeeId], [AssignedToEmployeeId],
     [AssignedDepartmentId], [HierarchyLevel], [Priority], [Weight], [Status], [StartDate], [DueDate], [UpdateBy])
VALUES
    (@TaskId, @TaskCode, @Title, @Description, @ParentTaskId, @AssignedByEmployeeId, @AssignedToEmployeeId,
     @AssignedDepartmentId, @HierarchyLevel, @Priority, @Weight, 'Assigned', @StartDate, @DueDate, @UpdateBy);";

                await tx.ExecuteNonQueryAsync(insertSql, new
                {
                    TaskId = taskId,
                    request.TaskCode,
                    request.Title,
                    request.Description,
                    request.ParentTaskId,
                    request.AssignedByEmployeeId,
                    request.AssignedToEmployeeId,
                    request.AssignedDepartmentId,
                    request.HierarchyLevel,
                    request.Priority,
                    request.Weight,
                    request.StartDate,
                    request.DueDate,
                    UpdateBy = updatedBy
                }, ct: ct).ConfigureAwait(false);

                const string histSql = @"
INSERT INTO [dbo].[TodoTaskHistory] ([TaskId], [FromStatus], [ToStatus], [ChangedBy], [Note])
VALUES (@TaskId, NULL, 'Assigned', @ChangedBy, N'Khởi tạo và giao nhiệm vụ mới.');";

                await tx.ExecuteNonQueryAsync(histSql, new { TaskId = taskId, ChangedBy = request.AssignedByEmployeeId }, ct: ct).ConfigureAwait(false);
            }, ct: ct).ConfigureAwait(false);

            return taskId;
        }

        public async Task TransitionStageAsync(Guid taskId, string currentStatus, UpdateTaskStageRequestDto request, CancellationToken ct = default)
        {
            await _db.HrmDb.ExecuteInTransactionAsync(async tx =>
            {
                const string updSql = @"
UPDATE [dbo].[TodoTask]
SET [Status] = @TargetStatus,
    [TesterEmployeeId] = COALESCE(@TesterEmployeeId, [TesterEmployeeId]),
    [TestedAt] = CASE WHEN @TargetStatus = 'Testing' OR @TestResult IS NOT NULL THEN GETDATE() ELSE [TestedAt] END,
    [TestResult] = COALESCE(@TestResult, [TestResult]),
    [TestNote] = COALESCE(@Note, [TestNote]),
    [CompletedAt] = CASE WHEN @TargetStatus = 'Completed' THEN GETDATE() ELSE [CompletedAt] END,
    [UpdateTime] = GETDATE(),
    [UpdateBy] = @ChangedBy
WHERE [TaskId] = @TaskId AND [IsDeleted] = 0;";

                await tx.ExecuteNonQueryAsync(updSql, new
                {
                    TaskId = taskId,
                    request.TargetStatus,
                    request.TesterEmployeeId,
                    request.TestResult,
                    request.Note,
                    ChangedBy = request.ChangedByEmployeeId
                }, ct: ct).ConfigureAwait(false);

                const string histSql = @"
INSERT INTO [dbo].[TodoTaskHistory] ([TaskId], [FromStatus], [ToStatus], [ChangedBy], [Note])
VALUES (@TaskId, @FromStatus, @ToStatus, @ChangedBy, @Note);";

                await tx.ExecuteNonQueryAsync(histSql, new
                {
                    TaskId = taskId,
                    FromStatus = currentStatus,
                    ToStatus = request.TargetStatus,
                    ChangedBy = request.ChangedByEmployeeId,
                    request.Note
                }, ct: ct).ConfigureAwait(false);
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task EvaluateTaskAsync(Guid taskId, EvaluateTaskRequestDto request, CancellationToken ct = default)
        {
            const string sql = @"
UPDATE [dbo].[TodoTask]
SET [Status] = 'Completed',
    [Score10] = @Score10,
    [EvaluatedByEmployeeId] = @EvaluatedBy,
    [EvaluatedAt] = GETDATE(),
    [EvaluationComment] = @Comment,
    [CompletedAt] = COALESCE([CompletedAt], GETDATE()),
    [UpdateTime] = GETDATE(),
    [UpdateBy] = @EvaluatedBy
WHERE [TaskId] = @TaskId AND [IsDeleted] = 0;";

            await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                TaskId = taskId,
                request.Score10,
                EvaluatedBy = request.EvaluatedByEmployeeId,
                Comment = request.EvaluationComment
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task<long> AddCommentAsync(Guid taskId, TodoTaskCommentDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[TodoTaskComment] ([TaskId], [IdEmployee], [Content])
OUTPUT INSERTED.[CommentId]
VALUES (@TaskId, @IdEmployee, @Content);";

            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                TaskId = taskId,
                request.IdEmployee,
                request.Content
            }, ct: ct).ConfigureAwait(false);
        }

        private static TodoTaskDto MapTask(DataRow r) => new()
        {
            TaskId = HrmDataMapper.GetGuid(r, "TaskId"),
            TaskCode = HrmDataMapper.GetString(r, "TaskCode"),
            Title = HrmDataMapper.GetString(r, "Title"),
            ParentTaskId = HrmDataMapper.GetNullableGuid(r, "ParentTaskId"),
            ParentTaskCode = HrmDataMapper.GetNullableString(r, "ParentTaskCode"),
            HierarchyLevel = HrmDataMapper.GetByte(r, "HierarchyLevel"),
            Priority = HrmDataMapper.GetByte(r, "Priority"),
            Weight = HrmDataMapper.GetDecimal(r, "Weight"),
            Status = HrmDataMapper.GetString(r, "Status"),
            StatusName = HrmDataMapper.GetString(r, "StatusName"),
            AssignedByEmployeeId = HrmDataMapper.GetString(r, "AssignedByEmployeeId"),
            AssignedByName = HrmDataMapper.GetNullableString(r, "AssignedByName"),
            AssignedToEmployeeId = HrmDataMapper.GetNullableString(r, "AssignedToEmployeeId"),
            AssignedToName = HrmDataMapper.GetNullableString(r, "AssignedToName"),
            AssignedDepartmentId = HrmDataMapper.GetNullableString(r, "AssignedDepartmentId"),
            AssignedDepartmentName = HrmDataMapper.GetNullableString(r, "AssignedDepartmentName"),
            TesterEmployeeId = HrmDataMapper.GetNullableString(r, "TesterEmployeeId"),
            TesterName = HrmDataMapper.GetNullableString(r, "TesterName"),
            TestedAt = HrmDataMapper.GetNullableDateTime(r, "TestedAt"),
            TestResult = HrmDataMapper.GetNullableString(r, "TestResult"),
            Score10 = HrmDataMapper.GetNullableDecimal(r, "Score10"),
            StarRating = HrmDataMapper.GetNullableDecimal(r, "StarRating"),
            EvaluatedByEmployeeId = HrmDataMapper.GetNullableString(r, "EvaluatedByEmployeeId"),
            EvaluatedByName = HrmDataMapper.GetNullableString(r, "EvaluatedByName"),
            EvaluatedAt = HrmDataMapper.GetNullableDateTime(r, "EvaluatedAt"),
            EvaluationComment = HrmDataMapper.GetNullableString(r, "EvaluationComment"),
            StartDate = HrmDataMapper.GetNullableDateTime(r, "StartDate"),
            DueDate = HrmDataMapper.GetNullableDateTime(r, "DueDate"),
            CompletedAt = HrmDataMapper.GetNullableDateTime(r, "CompletedAt"),
            IsLate = HrmDataMapper.GetBool(r, "IsLate")
        };
    }
}
