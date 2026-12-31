// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
// Thêm mới: Controller quản lý nhân sự, địa chỉ hành chính 3 cấp Việt Nam (Tỉnh/Quận/Phường), phòng ban và chức vụ.
using BLL.Interfaces;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Response;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [ContellationModule("HRM")]
    [Route("api/hrm")]
    public sealed class EmployeesController : ControllerBase
    {
        private readonly In_EmployeeService _service;

        public EmployeesController(In_EmployeeService service)
        {
            _service = service;
        }

        [HttpGet("employees")]
        [HrmAuthorize("HRM.Employee.Read")]
        public async Task<ActionResult<In_ApiResponse<List<In_EmployeeProfile>>>> GetEmployees(
            [FromQuery] string? departmentId, [FromQuery] string? keyword, CancellationToken ct)
        {
            List<In_EmployeeProfile> data = await _service.GetEmployeesAsync(departmentId, keyword, ct);
            return Ok(ResponseExtention<List<In_EmployeeProfile>>.Ok(data));
        }

        [HttpGet("employees/{id}")]
        [HrmAuthorize("HRM.Employee.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<In_EmployeeProfile>>> GetById(string id, CancellationToken ct)
        {
            In_EmployeeProfile data = await _service.GetEmployeeByIdAsync(id, ct);
            return Ok(ResponseExtention<In_EmployeeProfile>.Ok(data));
        }

        [HttpPost("employees")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<object>>> Create([FromBody] object requestObj, CancellationToken ct)
        {
            In_CreateEmployeeRequest request = ApiRequestMapper.MapAndValidate<In_CreateEmployeeRequest, En_CreateEmployeeRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.CreateEmployeeAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(new { request.Id }, "Thêm nhân sự thành công."));
        }

        [HttpPut("employees/{id}")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<object>>> Update(string id, [FromBody] object requestObj, CancellationToken ct)
        {
            In_UpdateEmployeeRequest request = ApiRequestMapper.MapAndValidate<In_UpdateEmployeeRequest, En_UpdateEmployeeRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.UpdateEmployeeAsync(id, request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Cập nhật nhân sự thành công."));
        }

        [HttpDelete("employees/{id}")]
        [HrmAuthorize("HRM.Employee.Delete")]
        public async Task<ActionResult<In_ApiResponse<object>>> Delete(string id, CancellationToken ct)
        {
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.DeleteEmployeeAsync(id, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã xóa mềm nhân sự."));
        }

        [HttpGet("employees/{id}/addresses")]
        [HrmAuthorize("HRM.Employee.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<List<In_EmployeeAddress>>>> GetAddresses(string id, CancellationToken ct)
            => Ok(ResponseExtention<List<In_EmployeeAddress>>.Ok(await _service.GetEmployeeAddressesAsync(id, ct)));

        [HttpPost("employees/{id}/addresses")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<int>>> AddAddress(string id, [FromBody] object requestObj, CancellationToken ct)
            {
            In_EmployeeAddressBase request = ApiRequestMapper.MapAndValidate<In_EmployeeAddressBase, En_CreateEmployeeAddressRequest>(requestObj);
            return  Ok(ResponseExtention<int>.Ok(await _service.AddEmployeeAddressAsync(id, request, ct), "Thêm địa chỉ thành công."));
        }

        // Thêm mới: Endpoint lấy danh sách liên hệ của nhân sự cho màn hình 02.2 Hồ sơ chi tiết (tab Liên hệ & Địa chỉ).
        [HttpGet("employees/{id}/contacts")]
        [HrmAuthorize("HRM.Employee.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<List<In_EmployeeContact>>>> GetContacts(string id, CancellationToken ct)
            => Ok(ResponseExtention<List<In_EmployeeContact>>.Ok(await _service.GetEmployeeContactsAsync(id, ct)));

        [HttpPost("employees/{id}/contacts")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<int>>> AddContact(string id, [FromBody] object requestObj, CancellationToken ct)
        {
            In_EmployeeContact request = ApiRequestMapper.MapAndValidate<In_EmployeeContact, En_EmployeeContact>(requestObj);
            request.IdEmployee = id;
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            int contactId = await _service.AddEmployeeContactAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<int>.Ok(contactId, "Lưu thông tin liên hệ thành công."));
        }

        // Thêm mới: Danh mục hành chính 2 cấp từ 01/07/2025 (Tỉnh/Thành phố -> Phường/Xã/Đặc khu).
        /// <summary>Lấy 34 Tỉnh/Thành phố theo địa giới mới.</summary>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Tỉnh/Thành phố mới.</returns>
        [HttpGet("locations/2025/provinces")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_VnProvince2025>>>> GetProvinces2025(CancellationToken ct)
            => Ok(ResponseExtention<List<In_VnProvince2025>>.Ok(await _service.GetProvinces2025Async(ct)));

        /// <summary>Lấy Phường/Xã/Đặc khu theo Tỉnh/Thành phố mới.</summary>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Phường/Xã/Đặc khu mới.</returns>
        [HttpGet("locations/2025/wards")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_VnWard2025>>>> GetWards2025(CancellationToken ct)
        {
            // Thêm mới: Nhận tham số truy vấn dưới dạng object và chuyển sang DTO để kiểm tra trước khi gọi BLL.
            object requestObj = Request.Query.ToDictionary(
                pair => pair.Key,
                pair => (object?)pair.Value.ToString(),
                System.StringComparer.OrdinalIgnoreCase);
            In_VnWard2025Query request = ApiRequestMapper.MapAndValidate<In_VnWard2025Query, En_VnWard2025Query>(requestObj);
            return Ok(ResponseExtention<List<In_VnWard2025>>.Ok(await _service.GetWardsByProvince2025Async(request.ProvinceId, ct)));
        }

        // Sửa: Giữ nguyên các endpoint cũ và dữ liệu cũ để client trước đây tiếp tục hoạt động.
        // Sửa: Đánh dấu endpoint cũ là lỗi thời nhưng giữ nguyên đường dẫn và dữ liệu trả về.
        [System.Obsolete("Dùng locations/2025/provinces.")]
        [HttpGet("locations/provinces")]
        [HrmAuthorize]
        #pragma warning disable CS0618 // Endpoint cũ chuyển tiếp tới dịch vụ đọc danh mục cũ.
        public async Task<ActionResult<In_ApiResponse<List<In_VnProvince>>>> GetProvinces(CancellationToken ct)
            => Ok(ResponseExtention<List<In_VnProvince>>.Ok(await _service.GetProvincesAsync(ct)));
        #pragma warning restore CS0618

        // Sửa: Đánh dấu endpoint cũ là lỗi thời nhưng giữ nguyên đường dẫn và dữ liệu trả về.
        [System.Obsolete("Địa giới mới không còn cấp Quận/Huyện; dùng locations/2025/wards.")]
        [HttpGet("locations/districts")]
        [HrmAuthorize]
        #pragma warning disable CS0618 // Endpoint cũ chuyển tiếp tới dịch vụ đọc danh mục cũ.
        public async Task<ActionResult<In_ApiResponse<List<In_VnDistrict>>>> GetDistricts([FromQuery] int provinceId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_VnDistrict>>.Ok(await _service.GetDistrictsByProvinceAsync(provinceId, ct)));
        #pragma warning restore CS0618

        // Sửa: Đánh dấu endpoint cũ là lỗi thời nhưng giữ nguyên đường dẫn và dữ liệu trả về.
        [System.Obsolete("Dùng locations/2025/wards?provinceId=...")]
        [HttpGet("locations/wards")]
        [HrmAuthorize]
        #pragma warning disable CS0618 // Endpoint cũ chuyển tiếp tới dịch vụ đọc danh mục cũ.
        public async Task<ActionResult<In_ApiResponse<List<In_VnWard>>>> GetWards([FromQuery] int districtId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_VnWard>>.Ok(await _service.GetWardsByDistrictAsync(districtId, ct)));
        #pragma warning restore CS0618

        [HttpGet("departments")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_Department>>>> GetDepartments(CancellationToken ct)
            => Ok(ResponseExtention<List<In_Department>>.Ok(await _service.GetDepartmentsAsync(ct)));

        [HttpGet("positions")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<In_CompanyPosition>>>> GetPositions(CancellationToken ct)
            => Ok(ResponseExtention<List<In_CompanyPosition>>.Ok(await _service.GetPositionsAsync(ct)));
    }
}
