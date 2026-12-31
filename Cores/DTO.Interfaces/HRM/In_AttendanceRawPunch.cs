// Thêm mới: Interface DTO ánh xạ bảng [AttendanceRawPunch] lưu dấu vết quẹt chấm công gốc để chống trùng.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceRawPunch : In_TenantEntity<long>
    {
        string? DeviceId { get; set; }
        string DeviceUserId { get; set; }
        string? IdEmployee { get; set; }
        DateTime PunchTime { get; set; }
        string PunchState { get; set; }
        string? VerifyMode { get; set; }
        string PunchHash { get; set; }
        long? ImportLogId { get; set; }
        long? AttendanceId { get; set; }
    }
}
