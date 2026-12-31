// Thêm mới: Interface Repository quản lý máy chấm công theo công ty.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendanceDeviceRepository : In_TenantRepository<In_AttendanceDevice, string>
    {
        Task<List<In_AttendanceDevice>> GetAutoSyncDevicesAsync(CancellationToken ct = default);
    }
}
