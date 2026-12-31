// Thêm mới: Interface DTO ánh xạ bảng [AttendanceImportLog] lưu lịch sử đồng bộ máy chấm công và nhập file chấm công.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceImportLog : In_TenantEntity<long>
    {
        string? DeviceId { get; set; }
        string SourceType { get; set; }
        string? SourceName { get; set; }
        DateTime StartedAt { get; set; }
        DateTime? FinishedAt { get; set; }
        int TotalRows { get; set; }
        int ImportedRows { get; set; }
        int DuplicateRows { get; set; }
        int FailedRows { get; set; }
        string Status { get; set; }
        string? ErrorSummary { get; set; }
    }
}
