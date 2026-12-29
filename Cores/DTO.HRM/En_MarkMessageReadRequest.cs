// Thêm mới: Thực thể đánh dấu đã đọc tin nhắn ánh xạ bảng [ChatMessageRead].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("ChatMessageRead", Schema = "dbo")]
    public sealed class En_MarkMessageReadRequest : In_MarkMessageReadRequest
    {
        [Range(1, long.MaxValue, ErrorMessage = "{0} phải hợp lệ.")]
        [Display(Name = "Mã tin nhắn")]
        public long MessageId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;
    }
}
