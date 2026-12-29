// Thêm mới: Interface gửi tin nhắn nội bộ (lớp nền cho In_ChatMessage).
namespace DTO.Interfaces.HRM
{
    public interface In_SendMessageRequest
    {
        string SenderEmployeeId { get; set; }
        string MessageType { get; set; }
        string? Content { get; set; }
        long? ReplyToMessageId { get; set; }
    }
}
