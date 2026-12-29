// Thêm mới: Interface kỳ công (mở/khóa/đóng) chặn ghi chấm công & đơn từ sau khi khóa (A3).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendancePeriod : In_TenantEntity<string>
    {
        string PeriodName { get; set; }
        int PeriodYear { get; set; }
        int PeriodMonth { get; set; }
        DateTime FromDate { get; set; }
        DateTime ToDate { get; set; }
        string Status { get; set; }
        string? LockedBy { get; set; }
        DateTime? LockedAt { get; set; }
        string? LockNote { get; set; }
    }
}
