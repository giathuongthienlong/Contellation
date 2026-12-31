// Thêm mới: Interface hội thoại nội bộ ánh xạ bảng [ChatConversation].
namespace DTO.Interfaces.HRM
{
    public interface In_ChatConversation
    {
        Guid ConversationId { get; set; }
        // Thêm mới: Bổ sung CompanyId để API (.NET 6+) luôn tuần tự hóa phạm vi công ty cho quy tắc chỉ xem công ty con trên WPF.
        string? CompanyId { get; set; }
        string ConversationType { get; set; }
        string? Title { get; set; }
        string? IdDepartment { get; set; }
        Guid? TaskId { get; set; }
        string CreatedBy { get; set; }
        DateTime CreateTime { get; set; }
        bool IsArchived { get; set; }
    }
}
