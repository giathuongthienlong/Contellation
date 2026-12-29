// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using DTO.HRM;

namespace BLL.HRM
{
    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================
    public sealed class ChatService : In_ChatService
    {
        private readonly In_ChatRepository _repo;

        public ChatService(In_ChatRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<In_ChatConversation>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default)
            => _repo.GetEmployeeConversationsAsync(employeeId, ct);

        public async Task<Guid> CreateConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CreateConversationAsync(request, ct).ConfigureAwait(false);
        }

        public Task<List<In_ChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
            => _repo.GetMessagesAsync(conversationId, limit, ct);

        public async Task<long> SendMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.SendMessageAsync(conversationId, request, ct).ConfigureAwait(false);
        }

        public async Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.MarkMessageReadAsync(conversationId, request, ct).ConfigureAwait(false);
        }
    }
}
