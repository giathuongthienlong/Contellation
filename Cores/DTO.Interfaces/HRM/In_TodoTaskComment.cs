// Thêm mới: Interface bình luận công việc ánh xạ bảng [TodoTaskComment].
namespace DTO.Interfaces.HRM
{
    public interface In_TodoTaskComment
    {
        long CommentId { get; set; }
        Guid TaskId { get; set; }
        string IdEmployee { get; set; }
        string Content { get; set; }
        DateTime CreateTime { get; set; }
    }
}
