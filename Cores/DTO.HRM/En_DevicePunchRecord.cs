// Thêm mới: DTO bản ghi quẹt chấm công chuẩn hóa trả về từ bộ chuyển đổi máy chấm công.
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    public sealed class En_DevicePunchRecord : In_DevicePunchRecord
    {
        public string DeviceUserId { get; set; } = string.Empty;
        public DateTime PunchTime { get; set; }
        public string PunchState { get; set; } = "Auto";
        public string VerifyMode { get; set; } = "Biometric";
    }
}
