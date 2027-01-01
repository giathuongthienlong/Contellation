// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_ChatRepository
    {
        // Sửa: Cho phép employeeId tùy chọn để quản trị viên xem các hội thoại thuộc phạm vi công ty được phép.
        // Thêm mới: Lấy danh sách tóm tắt hội thoại kèm số tin chưa đọc và tin nhắn cuối (dùng In_SqlExecute).
        Task<List<In_ChatConversationSummary>> GetConversationSummariesAsync(string? employeeId, CancellationToken ct = default);
        Task<List<In_ChatConversation>> GetEmployeeConversationsAsync(string? employeeId, CancellationToken ct = default);
        Task<Guid> CreateConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default);
        // Thêm mới: Lấy CompanyId của hội thoại trong phạm vi đọc của request (null nếu không thấy).
        Task<string?> GetConversationCompanyIdAsync(Guid conversationId, CancellationToken ct = default);
        Task<List<In_ChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default);
        Task<long> SendMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default);
        Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default);
    }
}
