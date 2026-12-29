// Thêm mới: Interface đơn nghỉ phép ánh xạ bảng [LeaveRequest].
namespace DTO.Interfaces.HRM
{
    public interface In_LeaveRequest
    {
        long LeaveRequestId { get; set; }
        string IdEmployee { get; set; }
        string LeaveTypeId { get; set; }
        DateTime FromDate { get; set; }
        DateTime ToDate { get; set; }
        decimal TotalDays { get; set; }
        string? Reason { get; set; }
        string Status { get; set; }
    }
}
