// Thêm mới: Repository ánh xạ mã chấm công máy -> nhân sự sử dụng hoàn toàn In_SqlExecute.
using Contellation.General.Interfaces.Server;
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendanceDeviceUserMapRepository : TenantRepositoryBase<In_AttendanceDeviceUserMap, En_AttendanceDeviceUserMap, long>, In_AttendanceDeviceUserMapRepository
    {
        public AttendanceDeviceUserMapRepository(In_HrmDbContext db) : base(db) { }

        public Task<List<In_AttendanceDeviceUserMap>> GetByDeviceAsync(string deviceId, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter
            {
                AllowedCompanyIds = allowedCompanyIds,
                OrderBy = nameof(En_AttendanceDeviceUserMap.DeviceUserId)
            };
            filter.Equals[nameof(En_AttendanceDeviceUserMap.DeviceId)] = deviceId;
            filter.Equals[nameof(En_AttendanceDeviceUserMap.IsDeleted)] = false;
            return Sql.SelectAsync<In_AttendanceDeviceUserMap, En_AttendanceDeviceUserMap>(filter, ct);
        }
    }
}
