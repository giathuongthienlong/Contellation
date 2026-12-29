// Thêm mới: Thực thể tạo hội thoại mới kế thừa En_ChatConversation (không trùng lặp thuộc tính).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    public sealed class En_CreateConversationRequest : En_ChatConversation, In_CreateConversationRequest
    {
        [SqlIgnore]
        public List<string> ParticipantEmployeeIds { get; set; } = new();
    }
}
