// Thêm mới: Thực thể tin nhắn nội bộ kế thừa En_SendMessageRequest ánh xạ bảng [ChatMessage] và [vw_ChatMessageDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("ChatMessage", Schema = "dbo", ViewName = "vw_ChatMessageDetail")]
    public sealed class En_ChatMessage : En_SendMessageRequest, In_ChatMessage
    {
        [SqlKey]
        [SqlIdentity]
        public long MessageId { get; set; }

        public Guid ConversationId { get; set; }

        [SqlColumn("ConversationType", ReadOnly = true)]
        public string ConversationType { get; set; } = string.Empty;

        [SqlColumn("ConversationTitle", ReadOnly = true)]
        public string? ConversationTitle { get; set; }

        [SqlColumn("SenderName", ReadOnly = true)]
        public string SenderName { get; set; } = string.Empty;

        public bool IsEdited { get; set; }
        public bool IsRecalled { get; set; }
        public DateTime SentAt { get; set; } = DateTime.Now;

        [SqlColumn("AttachmentCount", ReadOnly = true)]
        public int AttachmentCount { get; set; }

        [SqlColumn("AttachmentNames", ReadOnly = true)]
        public string? AttachmentNames { get; set; }

        [SqlColumn("LastMessageAt", ReadOnly = true)]
        public DateTime? LastMessageAt { get; set; }
    }
}
