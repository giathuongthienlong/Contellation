// Thêm mới: Controller quản lý máy chấm công (ZKTeco TCP 4370 / nhập file CSV/TXT), ánh xạ mã nhân sự và lịch sử đồng bộ.
using BLL.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using Contellation.General.Interfaces.Server;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Interfaces.HRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.HRM.Controllers
{
    [ApiController]
    [Route("api/hrm/attendance-devices")]
    [HrmAuthorize]
    [ContellationModule("HRM")]
    public sealed class AttendanceDevicesController : ControllerBase
    {
        private readonly In_AttendanceDeviceService _service;

        public AttendanceDevicesController(In_AttendanceDeviceService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<In_ApiResponse<object>>> GetDevices([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_AttendanceDevice.DeviceCode) };
            var res = await _service.GetPagedAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }

        [HttpPost]
        public async Task<ActionResult<In_ApiResponse<object>>> CreateDevice([FromBody] object request, CancellationToken ct)
        {
            In_AttendanceDevice payload = ApiRequestMapper.MapAndValidate<In_AttendanceDevice, En_AttendanceDevice>(request);
            if (string.IsNullOrWhiteSpace(payload.Id))
                payload.Id = "DEV_" + DateTime.UtcNow.ToString("yyMMddHHmmss");
            await _service.CreateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Đã đăng ký máy chấm công mới."));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<In_ApiResponse<object>>> UpdateDevice(string id, [FromBody] object request, CancellationToken ct)
        {
            In_AttendanceDevice payload = ApiRequestMapper.MapAndValidate<In_AttendanceDevice, En_AttendanceDevice>(request);
            payload.Id = id;
            await _service.UpdateAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(payload, "Đã cập nhật cấu hình máy chấm công."));
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<In_ApiResponse<object>>> DeleteDevice(string id, CancellationToken ct)
        {
            await _service.DeleteAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xóa máy chấm công."));
        }

        [HttpPost("{id}/test")]
        public async Task<ActionResult<In_ApiResponse<object>>> TestConnection(string id, CancellationToken ct)
        {
            var (success, message) = await _service.TestConnectionAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(new { success, message }, message));
        }

        [HttpPost("{id}/sync")]
        public async Task<ActionResult<In_ApiResponse<object>>> SyncDevice(string id, CancellationToken ct)
        {
            In_AttendanceImportLog result = await _service.SyncDeviceAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(result, $"Đồng bộ hoàn tất: {result.ImportedRows} dòng mới, {result.DuplicateRows} dòng trùng, {result.FailedRows} lỗi."));
        }

        [HttpPost("import-file")]
        public async Task<ActionResult<In_ApiResponse<object>>> ImportFile([FromBody] object request, CancellationToken ct)
        {
            In_AttendanceFileImportRequest payload = ApiRequestMapper.MapAndValidate<In_AttendanceFileImportRequest, En_AttendanceFileImportRequest>(request);
            In_AttendanceImportLog result = await _service.ImportFileAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(result, $"Nhập tệp hoàn tất: {result.ImportedRows} dòng mới, {result.DuplicateRows} dòng trùng, {result.FailedRows} lỗi."));
        }

        [HttpGet("{id}/user-maps")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetUserMaps(string id, CancellationToken ct)
        {
            var maps = await _service.GetUserMapsAsync(HttpContext.GetHrmPrincipal()!, id, ct);
            return Ok(ResponseExtention<object>.Ok(maps));
        }

        [HttpPost("user-maps")]
        public async Task<ActionResult<In_ApiResponse<object>>> UpsertUserMap([FromBody] object request, CancellationToken ct)
        {
            In_AttendanceDeviceUserMap payload = ApiRequestMapper.MapAndValidate<In_AttendanceDeviceUserMap, En_AttendanceDeviceUserMap>(request);
            In_AttendanceDeviceUserMap saved = await _service.UpsertUserMapAsync(HttpContext.GetHrmPrincipal()!, payload, ct);
            return Ok(ResponseExtention<object>.Ok(saved, "Đã lưu ánh xạ mã chấm công - nhân sự."));
        }

        [HttpDelete("user-maps/{mapId:long}")]
        public async Task<ActionResult<In_ApiResponse<object>>> DeleteUserMap(long mapId, CancellationToken ct)
        {
            await _service.DeleteUserMapAsync(HttpContext.GetHrmPrincipal()!, mapId, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xóa ánh xạ mã chấm công."));
        }

        [HttpGet("import-logs")]
        public async Task<ActionResult<In_ApiResponse<object>>> GetImportLogs([FromQuery] string? deviceId = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { PageIndex = page, PageSize = pageSize, OrderBy = nameof(En_AttendanceImportLog.StartedAt), OrderDescending = true };
            if (!string.IsNullOrWhiteSpace(deviceId))
                filter.Equals[nameof(En_AttendanceImportLog.DeviceId)] = deviceId.Trim();
            var res = await _service.GetImportLogsAsync(HttpContext.GetHrmPrincipal()!, filter, ct);
            return Ok(ResponseExtention<object>.Ok(res));
        }
    }
}
