// Thêm mới: Interface DTO ánh xạ bảng [AttendanceDeviceUserMap] liên kết mã người dùng trên máy chấm công với nhân sự.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceDeviceUserMap : In_TenantEntity<long>
    {
        string DeviceId { get; set; }
        string DeviceUserId { get; set; }
        string IdEmployee { get; set; }
        string? Note { get; set; }
    }
}
