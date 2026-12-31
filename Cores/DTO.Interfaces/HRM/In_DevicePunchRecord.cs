// Thêm mới: Interface DTO biểu diễn một bản ghi quẹt chấm công chuẩn hóa trả về từ In_AttendanceDeviceAdapter.
namespace DTO.Interfaces.HRM
{
    public interface In_DevicePunchRecord
    {
        string DeviceUserId { get; set; }
        DateTime PunchTime { get; set; }
        string PunchState { get; set; }
        string VerifyMode { get; set; }
    }
}
