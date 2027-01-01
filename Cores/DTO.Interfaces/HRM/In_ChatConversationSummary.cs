// Thêm mới: Interface tóm tắt hội thoại nhắn tin nội bộ (kế thừa In_ChatConversation, bổ sung số tin chưa đọc và tin nhắn cuối).
namespace DTO.Interfaces.HRM
{
    /// <summary>
    /// Thông tin tóm tắt hội thoại dùng cho danh sách hội thoại trên Mobile và Desktop.
    /// </summary>
    public interface In_ChatConversationSummary : In_ChatConversation
    {
        int UnreadCount { get; set; }
        long? LastMessageId { get; set; }
        string? LastMessageContent { get; set; }
        string? LastMessageSenderName { get; set; }
        DateTime? LastMessageAt { get; set; }
    }
}
