// Thêm mới: Interface đơn từ chấm công hợp nhất mở rộng cho đi muộn, về sớm, WFH, công tác, xác nhận công, nghỉ luân phiên, nghỉ việc, tạm hoãn (A2).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceRequest : In_TenantEntity<long>
    {
        string IdEmployee { get; set; }
        string RequestType { get; set; }
        string? LeaveTypeId { get; set; }
        DateTime FromDateTime { get; set; }
        DateTime ToDateTime { get; set; }
        decimal DurationHours { get; set; }
        decimal TotalDays { get; set; }
        string? Location { get; set; }
        string Reason { get; set; }
        string? AttachmentUrl { get; set; }
        string Status { get; set; }
        string? ApprovedBy { get; set; }
        DateTime? ApprovedAt { get; set; }
        string? ApprovalNote { get; set; }
        string? PeriodId { get; set; }
    }
}
