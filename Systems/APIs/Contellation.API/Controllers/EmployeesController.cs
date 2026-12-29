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
        public async Task<ActionResult<In_ApiResponse<List<EmployeeProfileDto>>>> GetEmployees(
            [FromQuery] string? departmentId, [FromQuery] string? keyword, CancellationToken ct)
        {
            List<EmployeeProfileDto> data = await _service.GetEmployeesAsync(departmentId, keyword, ct);
            return Ok(ResponseExtention<List<EmployeeProfileDto>>.Ok(data));
        }

        [HttpGet("employees/{id}")]
        [HrmAuthorize("HRM.Employee.ReadOwn")]
        public async Task<ActionResult<In_ApiResponse<EmployeeProfileDto>>> GetById(string id, CancellationToken ct)
        {
            EmployeeProfileDto data = await _service.GetEmployeeByIdAsync(id, ct);
            return Ok(ResponseExtention<EmployeeProfileDto>.Ok(data));
        }

        [HttpPost("employees")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<object>>> Create([FromBody] object requestObj, CancellationToken ct)
        {
            CreateEmployeeRequestDto request = ApiRequestMapper.MapAndValidate<CreateEmployeeRequestDto, CreateEmployeeRequestDto>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            await _service.CreateEmployeeAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<object>.Ok(new { request.Id }, "Thêm nhân sự thành công."));
        }

        [HttpPut("employees/{id}")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<object>>> Update(string id, [FromBody] object requestObj, CancellationToken ct)
        {
            UpdateEmployeeRequestDto request = ApiRequestMapper.MapAndValidate<UpdateEmployeeRequestDto, UpdateEmployeeRequestDto>(requestObj);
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
        public async Task<ActionResult<In_ApiResponse<List<EmployeeAddressDto>>>> GetAddresses(string id, CancellationToken ct)
            => Ok(ResponseExtention<List<EmployeeAddressDto>>.Ok(await _service.GetEmployeeAddressesAsync(id, ct)));

        [HttpPost("employees/{id}/addresses")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<int>>> AddAddress(string id, [FromBody] object requestObj, CancellationToken ct)
            {
            CreateEmployeeAddressRequestDto request = ApiRequestMapper.MapAndValidate<CreateEmployeeAddressRequestDto, CreateEmployeeAddressRequestDto>(requestObj);
            return  Ok(ResponseExtention<int>.Ok(await _service.AddEmployeeAddressAsync(id, request, ct), "Thêm địa chỉ thành công."));
        }

        [HttpPost("employees/{id}/contacts")]
        [HrmAuthorize("HRM.Employee.Write")]
        public async Task<ActionResult<In_ApiResponse<int>>> AddContact(string id, [FromBody] object requestObj, CancellationToken ct)
        {
            EmployeeContactDto request = ApiRequestMapper.MapAndValidate<EmployeeContactDto, EmployeeContactDto>(requestObj);
            request.IdEmployee = id;
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            int contactId = await _service.AddEmployeeContactAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<int>.Ok(contactId, "Lưu thông tin liên hệ thành công."));
        }

        // Danh mục hành chính 3 cấp Việt Nam (VnProvince -> VnDistrict -> VnWard)
        [HttpGet("locations/provinces")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<VnProvinceDto>>>> GetProvinces(CancellationToken ct)
            => Ok(ResponseExtention<List<VnProvinceDto>>.Ok(await _service.GetProvincesAsync(ct)));

        [HttpGet("locations/districts")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<VnDistrictDto>>>> GetDistricts([FromQuery] int provinceId, CancellationToken ct)
            => Ok(ResponseExtention<List<VnDistrictDto>>.Ok(await _service.GetDistrictsByProvinceAsync(provinceId, ct)));

        [HttpGet("locations/wards")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<VnWardDto>>>> GetWards([FromQuery] int districtId, CancellationToken ct)
            => Ok(ResponseExtention<List<VnWardDto>>.Ok(await _service.GetWardsByDistrictAsync(districtId, ct)));

        [HttpGet("departments")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<DepartmentDto>>>> GetDepartments(CancellationToken ct)
            => Ok(ResponseExtention<List<DepartmentDto>>.Ok(await _service.GetDepartmentsAsync(ct)));

        [HttpGet("positions")]
        [HrmAuthorize]
        public async Task<ActionResult<In_ApiResponse<List<CompanyPositionDto>>>> GetPositions(CancellationToken ct)
            => Ok(ResponseExtention<List<CompanyPositionDto>>.Ok(await _service.GetPositionsAsync(ct)));
    }
}
