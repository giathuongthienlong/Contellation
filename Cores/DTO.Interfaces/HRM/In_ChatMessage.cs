// Thêm mới: Interface tin nhắn nội bộ kế thừa In_SendMessageRequest ánh xạ từ [vw_ChatMessageDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_ChatMessage : In_SendMessageRequest
    {
        long MessageId { get; set; }
        Guid ConversationId { get; set; }
        string ConversationType { get; set; }
        string? ConversationTitle { get; set; }
        string SenderName { get; set; }
        bool IsEdited { get; set; }
        bool IsRecalled { get; set; }
        DateTime SentAt { get; set; }
        int AttachmentCount { get; set; }
        string? AttachmentNames { get; set; }
        DateTime? LastMessageAt { get; set; }
    }
}
