// Thêm mới: Thực thể thành viên hội thoại ánh xạ bảng [ChatParticipant].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("ChatParticipant", Schema = "dbo")]
    public sealed class En_ChatParticipant : In_ChatParticipant
    {
        [SqlKey]
        [SqlIdentity]
        public long ParticipantId { get; set; }
        public Guid ConversationId { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string MemberRole { get; set; } = "Member";
    }
}
