// Thêm mới: Dịch vụ nghiệp vụ BLL cho phân hệ 3 (To-do Task 3 bước chặt chẽ + thang 10/5 sao),
// phân hệ 4 (Lương chuẩn Việt Nam & KPI theo To-do Task) và phân hệ 5 (Nhắn tin nội bộ).
using DAL.HRM;
using DTO.HRM;

namespace BLL.HRM
{
    // ========================== PHÂN HỆ 3: TO-DO TASK ==========================

    public interface In_TodoTaskService
    {
        Task<List<TodoTaskDto>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default);
        Task<TodoTaskDto> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default);
        Task<Guid> CreateTaskAsync(CreateTodoTaskRequestDto request, string? updatedBy, CancellationToken ct = default);
        Task TransitionStageAsync(Guid taskId, UpdateTaskStageRequestDto request, CancellationToken ct = default);
        Task EvaluateTaskAsync(Guid taskId, EvaluateTaskRequestDto request, CancellationToken ct = default);
        Task<long> AddCommentAsync(Guid taskId, TodoTaskCommentDto request, CancellationToken ct = default);
    }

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
        public static bool IsValidStageTransition(string currentStatus, string targetStatus)
        {
            if (string.Equals(currentStatus, "Assigned", StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, "Testing", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(currentStatus, "Testing", StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, "Completed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetStatus, "Assigned", StringComparison.OrdinalIgnoreCase);

            return false; // Nhiệm vụ đã Completed không tự ý chuyển ngược trạng thái.
        }

        public Task<List<TodoTaskDto>> GetTasksAsync(string? assignedToId = null, string? departmentId = null, string? status = null, CancellationToken ct = default)
            => _repo.GetTasksAsync(assignedToId, departmentId, status, ct);

        public async Task<TodoTaskDto> GetTaskByIdAsync(Guid taskId, CancellationToken ct = default)
        {
            TodoTaskDto? task = await _repo.GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);
            if (task is null)
                throw new HrmBusinessException($"Không tìm thấy nhiệm vụ '{taskId}'.", 404, "TASK_NOT_FOUND");
            return task;
        }

        public async Task<Guid> CreateTaskAsync(CreateTodoTaskRequestDto request, string? updatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (string.IsNullOrWhiteSpace(request.AssignedToEmployeeId) && string.IsNullOrWhiteSpace(request.AssignedDepartmentId))
                throw new HrmBusinessException("Nhiệm vụ phải được giao cho ít nhất một nhân viên hoặc một phòng ban.", 400, "MISSING_ASSIGNEE");

            return await _repo.CreateTaskAsync(request, updatedBy, ct).ConfigureAwait(false);
        }

        public async Task TransitionStageAsync(Guid taskId, UpdateTaskStageRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            TodoTaskDto task = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);

            if (!IsValidStageTransition(task.Status, request.TargetStatus))
            {
                throw new HrmBusinessException(
                    $"Không thể chuyển trạng thái từ '{task.Status}' sang '{request.TargetStatus}'. Quy trình hợp lệ: Assigned -> Testing -> Completed (hoặc Testing trả về Assigned).",
                    400,
                    "INVALID_STAGE_TRANSITION");
            }

            await _repo.TransitionStageAsync(taskId, task.Status, request, ct).ConfigureAwait(false);
        }

        public async Task EvaluateTaskAsync(Guid taskId, EvaluateTaskRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            TodoTaskDto task = await GetTaskByIdAsync(taskId, ct).ConfigureAwait(false);

            if (string.Equals(task.Status, "Assigned", StringComparison.OrdinalIgnoreCase))
            {
                throw new HrmBusinessException(
                    "Nhiệm vụ đang ở bước 'Nhiệm vụ được giao' (Assigned), phải qua bước 'Kiểm thử' (Testing) trước khi chấm điểm hoàn thành.",
                    400,
                    "TASK_NOT_TESTED");
            }

            await _repo.EvaluateTaskAsync(taskId, request, ct).ConfigureAwait(false);
        }

        public async Task<long> AddCommentAsync(Guid taskId, TodoTaskCommentDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.AddCommentAsync(taskId, request, ct).ConfigureAwait(false);
        }
    }

    // ========================== PHÂN HỆ 4: LƯƠNG VN & KPI ==========================

    public interface In_PayrollKpiService
    {
        Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> CalculateKpiAsync(CalculateKpiRequestDto request, string? calculatedBy, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> CalculatePayrollAsync(CalculatePayrollRequestDto request, string? calculatedBy, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }

    public sealed class PayrollKpiService : In_PayrollKpiService
    {
        private readonly In_PayrollKpiRepository _repo;

        public PayrollKpiService(In_PayrollKpiRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default) => _repo.GetPeriodsAsync(ct);

        public async Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDate.Date < request.FromDate.Date)
                throw new HrmBusinessException("Ngày kết thúc kỳ lương không được nhỏ hơn ngày bắt đầu.", 400, "INVALID_PERIOD_RANGE");
            await _repo.CreatePeriodAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> CalculateKpiAsync(CalculateKpiRequestDto request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CalculateKpiFromTasksAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetKpiDetailsAsync(periodId, employeeId, ct);

        public async Task<List<PayrollSummaryDto>> CalculatePayrollAsync(CalculatePayrollRequestDto request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CalculateVnPayrollAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetPayrollSummariesAsync(periodId, employeeId, ct);
    }

    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================

    public interface In_ChatService
    {
        Task<List<ChatConversationDto>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default);
        Task<Guid> CreateConversationAsync(CreateConversationRequestDto request, CancellationToken ct = default);
        Task<List<ChatMessageDto>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default);
        Task<long> SendMessageAsync(Guid conversationId, SendMessageRequestDto request, CancellationToken ct = default);
        Task MarkMessageReadAsync(Guid conversationId, MarkMessageReadRequestDto request, CancellationToken ct = default);
    }

    public sealed class ChatService : In_ChatService
    {
        private readonly In_ChatRepository _repo;

        public ChatService(In_ChatRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<ChatConversationDto>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default)
            => _repo.GetEmployeeConversationsAsync(employeeId, ct);

        public async Task<Guid> CreateConversationAsync(CreateConversationRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CreateConversationAsync(request, ct).ConfigureAwait(false);
        }

        public Task<List<ChatMessageDto>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
            => _repo.GetMessagesAsync(conversationId, limit, ct);

        public async Task<long> SendMessageAsync(Guid conversationId, SendMessageRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.SendMessageAsync(conversationId, request, ct).ConfigureAwait(false);
        }

        public async Task MarkMessageReadAsync(Guid conversationId, MarkMessageReadRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.MarkMessageReadAsync(conversationId, request, ct).ConfigureAwait(false);
        }
    }
}
