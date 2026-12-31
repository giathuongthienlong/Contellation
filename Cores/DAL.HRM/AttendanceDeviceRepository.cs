// Thêm mới: Repository máy chấm công sử dụng hoàn toàn In_SqlExecute qua TenantRepositoryBase.
using Contellation.General.Interfaces.Server;
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendanceDeviceRepository : TenantRepositoryBase<In_AttendanceDevice, En_AttendanceDevice, string>, In_AttendanceDeviceRepository
    {
        public AttendanceDeviceRepository(In_HrmDbContext db) : base(db) { }

        // Thêm mới: Lấy tất cả máy chấm công đang bật tự động đồng bộ để chạy nền theo lịch.
        public Task<List<In_AttendanceDevice>> GetAutoSyncDevicesAsync(CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_AttendanceDevice.Id) };
            filter.Equals[nameof(En_AttendanceDevice.AutoSyncEnabled)] = true;
            filter.Equals[nameof(En_AttendanceDevice.IsActive)] = true;
            filter.Equals[nameof(En_AttendanceDevice.IsDeleted)] = false;
            return Sql.SelectAsync<In_AttendanceDevice, En_AttendanceDevice>(filter, ct);
        }
    }
}
