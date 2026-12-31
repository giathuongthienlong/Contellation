// Thêm mới: Interface Repository quản lý ánh xạ mã người dùng trên máy chấm công -> nhân sự.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendanceDeviceUserMapRepository : In_TenantRepository<In_AttendanceDeviceUserMap, long>
    {
        Task<List<In_AttendanceDeviceUserMap>> GetByDeviceAsync(string deviceId, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default);
    }
}
