// Thêm mới: Interface DTO ánh xạ bảng [AttendanceDevice] quản lý máy chấm công theo công ty.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceDevice : In_TenantEntity<string>
    {
        string DeviceCode { get; set; }
        string DeviceName { get; set; }
        string Protocol { get; set; }
        string? IpAddress { get; set; }
        int Port { get; set; }
        string? SerialNumber { get; set; }
        string? Location { get; set; }
        int CommKey { get; set; }
        int SyncIntervalMinutes { get; set; }
        bool AutoSyncEnabled { get; set; }
        bool IsActive { get; set; }
        DateTime? LastSyncAt { get; set; }
        string? LastSyncStatus { get; set; }
        string? LastError { get; set; }
    }
}
