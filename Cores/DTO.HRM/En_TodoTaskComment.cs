// Thêm mới: Thực thể bình luận công việc ánh xạ bảng [TodoTaskComment].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("TodoTaskComment", Schema = "dbo")]
    public sealed class En_TodoTaskComment : In_TodoTaskComment
    {
        [SqlKey]
        [SqlIdentity]
        public long CommentId { get; set; }

        public Guid TaskId { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Nội dung bình luận")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreateTime { get; set; } = DateTime.Now;
    }
}
