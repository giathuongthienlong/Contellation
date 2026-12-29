// Thêm mới: Interface đơn tăng ca ánh xạ bảng [OvertimeRequest].
namespace DTO.Interfaces.HRM
{
    public interface In_OvertimeRequest
    {
        long OvertimeRequestId { get; set; }
        string IdEmployee { get; set; }
        DateTime WorkDate { get; set; }
        TimeSpan FromTime { get; set; }
        TimeSpan ToTime { get; set; }
        decimal OvertimeHours { get; set; }
        string OvertimeType { get; set; }
        bool IsNightOvertime { get; set; }
        string? Reason { get; set; }
        string Status { get; set; }
    }
}
