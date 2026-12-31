// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using DTO.HRM;

namespace BLL.HRM
{
    // ========================== PHÂN HỆ 3: TO-DO TASK ==========================
    public sealed class TodoTaskService : In_TodoTaskService
    {
        private readonly In_TodoTaskRepository _repo;

        public TodoTaskService(In_TodoTaskRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        /// <summary>
        /// Kiểm tra luật chuyển bước bắt buộc: Assigned -> Testing -> Completed (và cho phép Testing trả lại Assigned khi chưa đạt).
        /// </summary>
        // Thêm mới: Đổi mã trạng thái thành tiếng Việt chỉ để hiển thị trong thông báo lỗi.
        private static string StatusLabel(string? status) => (status ?? string.Empty).ToUpperInvariant() switch
        {
            "ASSIGNED" => "Đã giao",
            "TESTING" => "Đang kiểm thử",
            "COMPLETED" => "Hoàn thành",
            _ => status ?? string.Empty
        };

        public static bool IsValidStageTransition(string currentStatus, string targetStatus)
        {
            if (string.Equals(currentStatus, "Assigned", StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, "Testing", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(currentStatus, "Testing", StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, "Completed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetStatus, "Assigned", StringComparison.OrdinalIgnoreCase);

            return false; // Nhiệm vụ đã Completed không tự ý chuyển ngược trạng thái.
        }

        public Task<List<In_TodoTask>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default)
            => _repo.GetTasksAsync(assignedToId, departmentId, status, ct);

        public async Task<In_TodoTask> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default)
        {
            In_TodoTask? task = await _repo.GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);
            if (task is null)
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                throw new HrmBusinessException($"Không tìm thấy công việc '{taskId}'.", 404, "TASK_NOT_FOUND");
            return task;
        }

        public async Task<Guid> CreateTaskAsync(In_TodoTaskCore request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (string.IsNullOrWhiteSpace(request.AssignedToEmployeeId) && string.IsNullOrWhiteSpace(request.AssignedDepartmentId))
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                throw new HrmBusinessException("Công việc phải được giao cho ít nhất một nhân viên hoặc một phòng ban.", 400, "MISSING_ASSIGNEE");

            return await _repo.CreateTaskAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task TransitionStageAsync(Guid taskId, In_UpdateTaskStageRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            In_TodoTask task = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);

            if (!IsValidStageTransition(task.Status, request.TargetStatus))
            {
                throw new HrmBusinessException(
                    // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                    $"Không thể chuyển trạng thái từ '{StatusLabel(task.Status)}' sang '{StatusLabel(request.TargetStatus)}'. Quy trình hợp lệ: Đã giao -> Đang kiểm thử -> Hoàn thành (hoặc Đang kiểm thử trả về Đã giao).",
                    400,
                    "INVALID_STAGE_TRANSITION");
            }

            // Thêm mới: Chỉ chuyển bước nhiệm vụ thuộc công ty đang làm việc (kể cả khi đang xem cả công ty con).
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            HrmTenantGuard.EnsureWritable((task as En_TodoTask)?.CompanyId, $"Không tìm thấy công việc '{taskId}'.", "TASK_NOT_FOUND");
            await _repo.TransitionStageAsync(taskId, task.Status, request, ct).ConfigureAwait(false);
        }

        public async Task EvaluateTaskAsync(Guid taskId, In_EvaluateTaskRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            In_TodoTask task = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);

            if (string.Equals(task.Status, "Assigned", StringComparison.OrdinalIgnoreCase))
            {
                throw new HrmBusinessException(
                    // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                    "Công việc đang ở bước 'Đã giao', phải qua bước 'Đang kiểm thử' trước khi chấm điểm hoàn thành.",
                    400,
                    "TASK_NOT_TESTED");
            }

            // Thêm mới: Chỉ đánh giá nhiệm vụ thuộc công ty đang làm việc.
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            HrmTenantGuard.EnsureWritable((task as En_TodoTask)?.CompanyId, $"Không tìm thấy công việc '{taskId}'.", "TASK_NOT_FOUND");
            await _repo.EvaluateTaskAsync(taskId, request, ct).ConfigureAwait(false);
        }

        public async Task<long> AddCommentAsync(Guid taskId, In_TodoTaskComment request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Bình luận không có CompanyId; chỉ cho bình luận nhiệm vụ thuộc công ty đang làm việc.
            In_TodoTask task = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            HrmTenantGuard.EnsureWritable((task as En_TodoTask)?.CompanyId, $"Không tìm thấy công việc '{taskId}'.", "TASK_NOT_FOUND");
            return await _repo.AddCommentAsync(taskId, request, ct).ConfigureAwait(false);
        }

        // Thêm mới: Trả bình luận nhiệm vụ sau khi xác nhận nhiệm vụ thuộc phạm vi đọc của người dùng.
        public async Task<List<In_TodoTaskComment>> GetCommentsAsync(Guid taskId, CancellationToken ct = default)
        {
            _ = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);
            return await _repo.GetCommentsAsync(taskId, ct).ConfigureAwait(false);
        }

        // Thêm mới: Trả lịch sử chuyển bước nhiệm vụ sau khi xác nhận nhiệm vụ thuộc phạm vi đọc của người dùng.
        public async Task<List<In_TodoTaskHistory>> GetHistoryAsync(Guid taskId, CancellationToken ct = default)
        {
            _ = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);
            return await _repo.GetHistoryAsync(taskId, ct).ConfigureAwait(false);
        }
    }
}
