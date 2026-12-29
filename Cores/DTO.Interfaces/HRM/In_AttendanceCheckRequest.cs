// Thêm mới: Interface yêu cầu chấm công vào/ra ca.
namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceCheckRequest
    {
        string IdEmployee { get; set; }
        string ShiftId { get; set; }
        DateTime? WorkDate { get; set; }
        string CheckInMethod { get; set; }
        string? Note { get; set; }
    }
}
