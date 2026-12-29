// Thêm mới: Interface gốc cho mọi thực thể nghiệp vụ có khóa chính, thời gian tạo/cập nhật và xóa mềm.
namespace DTO.Interfaces.Base
{
    public interface In_AuditableEntity<TKey>
    {
        TKey Id { get; set; }
        DateTime CreateTime { get; set; }
        DateTime? UpdateTime { get; set; }
        string? UpdateBy { get; set; }
        bool IsDeleted { get; set; }
    }
}
