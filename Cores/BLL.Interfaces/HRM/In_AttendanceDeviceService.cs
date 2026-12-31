// Thêm mới: Interface Service quản lý máy chấm công, ánh xạ nhân sự, đồng bộ tự động/thủ công và nhập file chấm công.
using BLL.Interfaces;
using Contellation.General.Interfaces.Server;
using DTO.HRM;
using DTO.Interfaces.Base;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_AttendanceDeviceService : In_TenantCrudService<In_AttendanceDevice, string>
    {
        Task<(bool Success, string Message)> TestConnectionAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default);
        Task<In_AttendanceImportLog> SyncDeviceAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default);
        Task<In_AttendanceImportLog> ImportFileAsync(HrmJwtPrincipal principal, In_AttendanceFileImportRequest request, CancellationToken ct = default);
        Task<List<In_AttendanceDeviceUserMap>> GetUserMapsAsync(HrmJwtPrincipal principal, string deviceId, CancellationToken ct = default);
        Task<In_AttendanceDeviceUserMap> UpsertUserMapAsync(HrmJwtPrincipal principal, In_AttendanceDeviceUserMap map, CancellationToken ct = default);
        Task DeleteUserMapAsync(HrmJwtPrincipal principal, long mapId, CancellationToken ct = default);
        Task<In_PagedResult<In_AttendanceImportLog>> GetImportLogsAsync(HrmJwtPrincipal principal, SqlQueryFilter filter, CancellationToken ct = default);
        Task RunScheduledAutoSyncAsync(CancellationToken ct = default);
    }
}
