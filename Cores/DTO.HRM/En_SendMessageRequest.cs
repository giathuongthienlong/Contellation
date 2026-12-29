// Thêm mới: Thực thể gửi tin nhắn nội bộ (lớp nền cho En_ChatMessage).
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public class En_SendMessageRequest : In_SendMessageRequest
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người gửi")]
        public string SenderEmployeeId { get; set; } = string.Empty;

        [RegularExpression("^(Text|Image|File|System)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Loại tin nhắn")]
        public string MessageType { get; set; } = "Text";

        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Nội dung tin nhắn")]
        public string? Content { get; set; }

        public long? ReplyToMessageId { get; set; }
    }
}
