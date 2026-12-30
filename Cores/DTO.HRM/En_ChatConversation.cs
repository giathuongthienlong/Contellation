// Thêm mới: Thực thể hội thoại nội bộ ánh xạ bảng [ChatConversation] (lớp nền cho En_CreateConversationRequest).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("ChatConversation", Schema = "dbo")]
    public class En_ChatConversation : In_ChatConversation
    {
        [SqlKey]
        public Guid ConversationId { get; set; }

        [Required]
        [RegularExpression("^(Direct|Department|Group|Task)$", ErrorMessage = "{0} phải là Direct/Department/Group/Task.")]
        [Display(Name = "Loại hội thoại")]
        public string ConversationType { get; set; } = "Direct";

        [StringLength(150)]
        public string? Title { get; set; }

        [StringLength(10)]
        public string? IdDepartment { get; set; }

        public Guid? TaskId { get; set; }

        [Required]
        [StringLength(12)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreateTime { get; set; } = DateTime.Now;
        public bool IsArchived { get; set; }
    
        // Thêm mới: Cột CompanyId của bảng để bộ sinh truy vấn tự lọc theo phạm vi công ty của request và ép công ty khi thêm mới.
        [SqlTenantColumn]
        [StringLength(50)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
