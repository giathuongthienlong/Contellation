// Thêm mới: DTO tóm tắt hội thoại nhắn tin nội bộ kế thừa En_ChatConversation (không lặp lại trường).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    /// <summary>
    /// Thực thể tóm tắt hội thoại gồm số tin chưa đọc và nội dung tin nhắn mới nhất.
    /// </summary>
    public sealed class En_ChatConversationSummary : En_ChatConversation, In_ChatConversationSummary
    {
        [SqlIgnore]
        public int UnreadCount { get; set; }

        [SqlIgnore]
        public long? LastMessageId { get; set; }

        [SqlIgnore]
        public string? LastMessageContent { get; set; }

        [SqlIgnore]
        public string? LastMessageSenderName { get; set; }

        [SqlIgnore]
        public DateTime? LastMessageAt { get; set; }
    }
}
