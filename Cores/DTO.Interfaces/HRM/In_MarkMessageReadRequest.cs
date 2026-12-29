// Thêm mới: Interface đánh dấu đã đọc tin nhắn ánh xạ bảng [ChatMessageRead].
namespace DTO.Interfaces.HRM
{
    public interface In_MarkMessageReadRequest
    {
        long MessageId { get; set; }
        string IdEmployee { get; set; }
    }
}
