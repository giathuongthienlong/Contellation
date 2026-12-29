using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_ChatRepository
    {
        Task<List<ChatConversationDto>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default);
        Task<Guid> CreateConversationAsync(CreateConversationRequestDto request, CancellationToken ct = default);
        Task<List<ChatMessageDto>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default);
        Task<long> SendMessageAsync(Guid conversationId, SendMessageRequestDto request, CancellationToken ct = default);
        Task MarkMessageReadAsync(Guid conversationId, MarkMessageReadRequestDto request, CancellationToken ct = default);
    }
}
