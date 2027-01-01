// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_ChatService
    {
        // Sửa: Cho phép employeeId tùy chọn để quản trị viên xem các hội thoại thuộc phạm vi công ty được phép.
        // Thêm mới: Lấy danh sách tóm tắt hội thoại kèm số tin chưa đọc và tin nhắn cuối.
        Task<List<In_ChatConversationSummary>> GetConversationSummariesAsync(string? employeeId, CancellationToken ct = default);
        Task<List<In_ChatConversation>> GetEmployeeConversationsAsync(string? employeeId, CancellationToken ct = default);
        Task<Guid> CreateConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default);
        Task<List<In_ChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default);
        Task<long> SendMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default);
        Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default);
    }
}
