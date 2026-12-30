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

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("ConversationType", ReadOnly = true, ViewOnly = true)]
        public string ConversationType { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("ConversationTitle", ReadOnly = true, ViewOnly = true)]
        public string? ConversationTitle { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("SenderName", ReadOnly = true, ViewOnly = true)]
        public string SenderName { get; set; } = string.Empty;

        public bool IsEdited { get; set; }
        public bool IsRecalled { get; set; }
        public DateTime SentAt { get; set; } = DateTime.Now;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AttachmentCount", ReadOnly = true, ViewOnly = true)]
        public int AttachmentCount { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AttachmentNames", ReadOnly = true, ViewOnly = true)]
        public string? AttachmentNames { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("LastMessageAt", ReadOnly = true, ViewOnly = true)]
        public DateTime? LastMessageAt { get; set; }
    
        // Thêm mới: CompanyId của nhân viên/hội thoại cha, chỉ có trên View, dùng để lọc theo phạm vi công ty; không ghi xuống bảng gốc.
        [SqlTenantColumn]
        [SqlColumn("CompanyId", ReadOnly = true, ViewOnly = true)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
