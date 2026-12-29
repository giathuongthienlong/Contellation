// Thêm mới: Interface thành viên tham gia hội thoại ánh xạ bảng [ChatParticipant].
namespace DTO.Interfaces.HRM
{
    public interface In_ChatParticipant
    {
        long ParticipantId { get; set; }
        Guid ConversationId { get; set; }
        string IdEmployee { get; set; }
        string MemberRole { get; set; }
    }
}
