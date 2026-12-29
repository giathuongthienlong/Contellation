// Thêm mới: Interface tạo hội thoại mới kế thừa In_ChatConversation (không lặp trường).
namespace DTO.Interfaces.HRM
{
    public interface In_CreateConversationRequest : In_ChatConversation
    {
        List<string> ParticipantEmployeeIds { get; set; }
    }
}
