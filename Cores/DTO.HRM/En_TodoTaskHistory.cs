// Thêm mới: Thực thể lịch sử chuyển trạng thái công việc ánh xạ bảng [TodoTaskHistory].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("TodoTaskHistory", Schema = "dbo")]
    public sealed class En_TodoTaskHistory : In_TodoTaskHistory
    {
        [SqlKey]
        [SqlIdentity]
        public long HistoryId { get; set; }
        public Guid TaskId { get; set; }
        public string FromStatus { get; set; } = string.Empty;
        public string ToStatus { get; set; } = string.Empty;
        // Sửa: Bảng lịch sử lưu người chuyển trạng thái trong cột ChangedBy.
        [SqlColumn("ChangedBy")]
        public string ChangedByEmployeeId { get; set; } = string.Empty;
        public string? Note { get; set; }
    }
}
