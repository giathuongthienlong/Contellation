// Thêm mới: Interface lịch sử chuyển trạng thái công việc ánh xạ bảng [TodoTaskHistory].
namespace DTO.Interfaces.HRM
{
    public interface In_TodoTaskHistory
    {
        long HistoryId { get; set; }
        Guid TaskId { get; set; }
        string FromStatus { get; set; }
        string ToStatus { get; set; }
        string ChangedByEmployeeId { get; set; }
        string? Note { get; set; }
    }
}
