// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using Contellation.General.Interfaces.Server;
using DTO.HRM;

namespace BLL.HRM
{
    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================
    public sealed class ChatService : In_ChatService
    {
        private readonly In_ChatRepository _repo;
        // Thêm mới: Dùng để kiểm tra công ty của người tạo/thành viên hội thoại và người gửi tin nhắn.
        private readonly In_EmployeeRepository _employeeRepo;

        public ChatService(In_ChatRepository repo, In_EmployeeRepository employeeRepo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _employeeRepo = employeeRepo ?? throw new ArgumentNullException(nameof(employeeRepo));
        }

        // Thêm mới: Hội thoại phải thuộc phạm vi đọc của request thì mới được xem tin nhắn.
        private async Task EnsureConversationReadableAsync(Guid conversationId, CancellationToken ct)
        {
            string? companyId = await _repo.GetConversationCompanyIdAsync(conversationId, ct).ConfigureAwait(false);
            if (companyId is null && SqlTenantScopeAccessor.Current is not null)
                throw new BLL.Exceptions.HrmBusinessException($"Không tìm thấy hội thoại '{conversationId}'.", 404, "CONVERSATION_NOT_FOUND");
            HrmTenantGuard.EnsureReadable(companyId, $"Không tìm thấy hội thoại '{conversationId}'.", "CONVERSATION_NOT_FOUND");
        }

        // Thêm mới: Chỉ gửi tin/đánh dấu đã đọc trong hội thoại thuộc công ty đang làm việc.
        private async Task EnsureConversationWritableAsync(Guid conversationId, CancellationToken ct)
        {
            string? companyId = await _repo.GetConversationCompanyIdAsync(conversationId, ct).ConfigureAwait(false);
            if (companyId is null)
                throw new BLL.Exceptions.HrmBusinessException($"Không tìm thấy hội thoại '{conversationId}'.", 404, "CONVERSATION_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy hội thoại '{conversationId}'.", "CONVERSATION_NOT_FOUND");
        }

        // Thêm mới: Nhân viên liên quan tới hội thoại phải thuộc công ty đang làm việc.
        private async Task EnsureEmployeeWritableAsync(string employeeId, CancellationToken ct)
        {
            string? companyId = await _employeeRepo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
            if (companyId is null)
                throw new BLL.Exceptions.HrmBusinessException($"Không tìm thấy nhân sự có mã '{employeeId}'.", 404, "EMPLOYEE_NOT_FOUND");
            HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy nhân sự có mã '{employeeId}'.", "EMPLOYEE_NOT_FOUND");
        }

        // Sửa: Cho phép employeeId rỗng (quản trị viên không gắn mã nhân sự) xem toàn bộ hội thoại thuộc phạm vi công ty được đọc.
        // Thêm mới: Trả danh sách tóm tắt hội thoại kèm số tin chưa đọc và tin nhắn cuối trong phạm vi công ty được phép.
        public async Task<List<In_ChatConversationSummary>> GetConversationSummariesAsync(string? employeeId, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(employeeId))
            {
                string? companyId = await _employeeRepo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
                if (companyId is null && SqlTenantScopeAccessor.Current is not null)
                    return new List<In_ChatConversationSummary>();
            }
            return await _repo.GetConversationSummariesAsync(employeeId, ct).ConfigureAwait(false);
        }

        public async Task<List<In_ChatConversation>> GetEmployeeConversationsAsync(string? employeeId, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(employeeId))
            {
                string? companyId = await _employeeRepo.GetEmployeeCompanyIdAsync(employeeId, ct).ConfigureAwait(false);
                if (companyId is null && SqlTenantScopeAccessor.Current is not null)
                    return new List<In_ChatConversation>();
            }
            return await _repo.GetEmployeeConversationsAsync(employeeId, ct).ConfigureAwait(false);
        }

        public async Task<Guid> CreateConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Người tạo và mọi thành viên phải thuộc công ty đang làm việc; CompanyId hội thoại được ép theo cmp khi INSERT.
            await EnsureEmployeeWritableAsync(request.CreatedBy, ct).ConfigureAwait(false);
            if (request.ParticipantEmployeeIds is not null)
            {
                foreach (string id in request.ParticipantEmployeeIds.Where(x => !string.IsNullOrWhiteSpace(x)))
                    await EnsureEmployeeWritableAsync(id.Trim(), ct).ConfigureAwait(false);
            }
            return await _repo.CreateConversationAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<List<In_ChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
        {
            await EnsureConversationReadableAsync(conversationId, ct).ConfigureAwait(false);
            return await _repo.GetMessagesAsync(conversationId, limit, ct).ConfigureAwait(false);
        }

        public async Task<long> SendMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await EnsureConversationWritableAsync(conversationId, ct).ConfigureAwait(false);
            await EnsureEmployeeWritableAsync(request.SenderEmployeeId, ct).ConfigureAwait(false);
            return await _repo.SendMessageAsync(conversationId, request, ct).ConfigureAwait(false);
        }

        public async Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await EnsureConversationWritableAsync(conversationId, ct).ConfigureAwait(false);
            await _repo.MarkMessageReadAsync(conversationId, request, ct).ConfigureAwait(false);
        }
    }
}
