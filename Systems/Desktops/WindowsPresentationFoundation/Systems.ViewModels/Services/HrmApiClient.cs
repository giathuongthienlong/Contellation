// Thêm mới: Tầng HTTP client thuần BCL (HttpClient + System.Text.Json) kết nối Contellation.API, tự động gắn Bearer JWT, làm mới phiên khi 401 và ánh xạ qua ObjectMapper.MapObjectToClass<In_X, En_X>.
using Contellation.Genaral.Heplers;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.HRM;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Systems.Interfaces;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Client gọi API HRM theo chuẩn gửi object / nhận object rồi ánh xạ bằng ObjectMapper.MapObjectToClass.
    /// </summary>
    public sealed class HrmApiClient : In_HrmApiClient, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;
        private readonly In_HrmSessionStore _session;
        private readonly SemaphoreSlim _refreshGate = new(1, 1);

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public HrmApiClient(In_HrmApiConfig config, In_HrmSessionStore session, HttpClient? httpClient = null)
        {
            _session = session;
            if (httpClient is not null)
            {
                _httpClient = httpClient;
                _ownsHttpClient = false;
            }
            else
            {
                // Sửa: Tắt tự động chuyển hướng của HttpClientHandler để tự xử lý 307/308 cùng máy chủ (HTTP -> HTTPS) mà không bị mất header Authorization: Bearer.
                var handler = new HttpClientHandler
                {
                    AllowAutoRedirect = false
                };
                _httpClient = new HttpClient(handler, disposeHandler: true)
                {
                    BaseAddress = new Uri(NormalizeBaseUrl(config.BaseUrl)),
                    Timeout = TimeSpan.FromSeconds(Math.Max(5, config.TimeoutSeconds))
                };
                _ownsHttpClient = true;
            }
        }

        private static string NormalizeBaseUrl(string? baseUrl)
        {
            string url = string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost:5108" : baseUrl.Trim();
            return url.EndsWith('/') ? url : url + "/";
        }

        public async Task<In_LoginResponse> LoginAsync(In_Login request, CancellationToken ct = default)
        {
            object payload = new
            {
                usernameOrEmail = request.UsernameOrEmail,
                password = request.Password,
                deviceInfo = string.IsNullOrWhiteSpace(request.DeviceInfo) ? $"WPF-Desktop/{Environment.MachineName}" : request.DeviceInfo
            };

            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/auth/login", payload, requireAuth: false, allowRefreshRetry: false, ct);
            In_LoginResponse mapped = MapLoginResponse(data);
            _session.ApplyLoginResponse(mapped);
            return mapped;
        }

        public async Task<In_LoginResponse> RefreshTokenAsync(CancellationToken ct = default)
        {
            string refreshToken = _session.RefreshToken;
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new HrmApiException("Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.", 401, "NO_REFRESH_TOKEN");

            object payload = new { refreshToken };
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/auth/refresh", payload, requireAuth: false, allowRefreshRetry: false, ct);
            In_LoginResponse mapped = MapLoginResponse(data);
            _session.ApplyLoginResponse(mapped, _session.ActiveModuleCode);
            return mapped;
        }

        public async Task LogoutAsync(CancellationToken ct = default)
        {
            string refreshToken = _session.RefreshToken;
            try
            {
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    object payload = new { refreshToken };
                    await SendAsync(HttpMethod.Post, "api/hrm/auth/logout", payload, requireAuth: false, allowRefreshRetry: false, ct);
                }
            }
            catch
            {
                // Luôn xóa phiên cục bộ kể cả khi máy chủ không phản hồi lúc đăng xuất.
            }
            finally
            {
                _session.Clear();
            }
        }

        public async Task<(string ActiveCompanyId, List<En_Company> Companies)> GetMyCompaniesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/auth/me/companies", null, requireAuth: true, allowRefreshRetry: true, ct);
            string activeId = GetStringProperty(data, "activeCompanyId") ?? _session.ActiveCompanyId;
            List<En_Company> companies = new();

            if (TryGetPropertyIgnoreCase(data, "companies", out JsonElement compArr) && compArr.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in compArr.EnumerateArray())
                    companies.Add((En_Company)ObjectMapper.MapObjectToClass<In_Company, En_Company>(item));
            }

            _session.UpdateAccessibleCompanies(activeId, companies);
            return (activeId, companies);
        }

        public async Task<In_LoginResponse> SwitchCompanyAsync(string companyId, CancellationToken ct = default)
        {
            object payload = new { companyId };
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/auth/switch-company", payload, requireAuth: true, allowRefreshRetry: true, ct);
            In_LoginResponse mapped = MapLoginResponse(data);
            _session.ApplyLoginResponse(mapped, _session.ActiveModuleCode);
            return mapped;
        }

        public async Task<List<En_AppModule>> GetMyModulesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/auth/me/modules", null, requireAuth: true, allowRefreshRetry: true, ct);
            List<En_AppModule> modules = MapList<In_AppModule, En_AppModule>(data);
            _session.UpdateAllowedModules(modules);
            return modules;
        }

        public async Task<List<En_UserMenuTreeNode>> GetMyMenusAsync(string? moduleCode = null, CancellationToken ct = default)
        {
            string query = string.IsNullOrWhiteSpace(moduleCode)
                ? "api/hrm/menus/my"
                : $"api/hrm/menus/my?moduleCode={Uri.EscapeDataString(moduleCode.Trim())}";

            JsonElement data = await SendAsync(HttpMethod.Get, query, null, requireAuth: true, allowRefreshRetry: true, ct);
            List<En_UserMenuTreeNode> nodes = new();
            if (data.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement elem in data.EnumerateArray())
                    nodes.Add(MapMenuNode(elem));
            }

            return nodes;
        }

        // Thay đổi: Hỗ trợ lọc theo phòng ban và từ khóa cho màn hình 02.1 Danh sách nhân sự.
        // Giữ nguyên chữ ký gốc tương thích HrmDashboardAggregator.
        public Task<List<En_EmployeeProfile>> GetEmployeesAsync(CancellationToken ct = default)
            => GetEmployeesAsync(null, null, ct);

        public Task<List<En_AttendanceDetail>> GetAttendanceAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default)
            => GetAttendanceDetailsAsync(null, fromDate, toDate, ct);

        public async Task<List<En_TodoTask>> GetTasksAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/tasks", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_TodoTask, En_TodoTask>(data);
        }

        public async Task<List<En_EmployeeViolation>> GetViolationsAsync(int pageSize = 50, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/violations?page=1&pageSize={pageSize}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeViolation, En_EmployeeViolation>(data);
        }

        public async Task<List<En_EmployeeProfile>> GetEmployeesAsync(string? departmentId, string? keyword, CancellationToken ct = default)
        {
            List<string> q = new();
            if (!string.IsNullOrWhiteSpace(departmentId)) q.Add("departmentId=" + Uri.EscapeDataString(departmentId.Trim()));
            if (!string.IsNullOrWhiteSpace(keyword)) q.Add("keyword=" + Uri.EscapeDataString(keyword.Trim()));
            string path = q.Count > 0 ? "api/hrm/employees?" + string.Join("&", q) : "api/hrm/employees";
            JsonElement data = await SendAsync(HttpMethod.Get, path, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeProfile, En_EmployeeProfile>(data);
        }

        // Thêm mới: Lấy chi tiết một hồ sơ nhân sự theo mã cho màn hình 02.2 & 02.3.
        public async Task<En_EmployeeProfile> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return (En_EmployeeProfile)ObjectMapper.MapObjectToClass<In_EmployeeProfile, En_EmployeeProfile>(data);
        }

        // Thêm mới: Tạo hồ sơ nhân sự mới qua API.
        public async Task<string> CreateEmployeeAsync(In_CreateEmployeeRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/employees", request, requireAuth: true, allowRefreshRetry: true, ct);
            return GetStringProperty(data, "id") ?? request.Id;
        }

        // Thêm mới: Cập nhật hồ sơ nhân sự qua API.
        public async Task UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, CancellationToken ct = default)
        {
            await SendAsync(HttpMethod.Put, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}", request, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thêm mới: Xóa mềm nhân sự qua API.
        public async Task DeleteEmployeeAsync(string employeeId, CancellationToken ct = default)
        {
            await SendAsync(HttpMethod.Delete, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}", null, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thêm mới: Lấy danh sách địa chỉ 3 cấp Việt Nam của nhân sự.
        public async Task<List<En_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}/addresses", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeAddress, En_EmployeeAddress>(data);
        }

        // Sửa: Thêm địa chỉ nhân sự theo Ward2025Id của mô hình 2 cấp; vẫn tương thích WardId cũ.
        public async Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}/addresses", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.Number && data.TryGetInt32(out int id) ? id : 0;
        }

        // Thêm mới: Lấy danh sách thông tin liên hệ của nhân sự.
        public async Task<List<En_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}/contacts", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeContact, En_EmployeeContact>(data);
        }

        // Thêm mới: Lưu thông tin liên hệ và người liên hệ khẩn cấp cho nhân sự.
        public async Task<int> AddEmployeeContactAsync(string employeeId, In_EmployeeContact request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/employees/{Uri.EscapeDataString(employeeId)}/contacts", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.Number && data.TryGetInt32(out int id) ? id : 0;
        }

        // Thêm mới: Lấy danh mục Tỉnh/Thành phố Việt Nam.
        // Sửa: Giữ lời gọi endpoint cũ để tương thích.
        [System.Obsolete("Dùng GetProvinces2025Async.")]
        public async Task<List<En_VnProvince>> GetProvincesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/locations/provinces", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_VnProvince, En_VnProvince>(data);
        }

        // Thêm mới: Lấy danh mục Quận/Huyện theo Tỉnh/Thành phố.
        // Sửa: Giữ lời gọi endpoint cũ để tương thích.
        [System.Obsolete("Địa giới mới không còn cấp Quận/Huyện; dùng GetWardsByProvince2025Async.")]
        public async Task<List<En_VnDistrict>> GetDistrictsAsync(int provinceId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/locations/districts?provinceId={provinceId}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_VnDistrict, En_VnDistrict>(data);
        }

        // Thêm mới: Lấy danh mục Phường/Xã theo Quận/Huyện.
        // Sửa: Giữ lời gọi endpoint cũ để tương thích.
        [System.Obsolete("Dùng GetWardsByProvince2025Async.")]
        public async Task<List<En_VnWard>> GetWardsAsync(int districtId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/locations/wards?districtId={districtId}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_VnWard, En_VnWard>(data);
        }

        // Thêm mới: Lấy Tỉnh/Thành phố mới và chuyển object nhận được thành lớp DTO.
        /// <inheritdoc />
        public async Task<List<En_VnProvince2025>> GetProvinces2025Async(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/locations/2025/provinces", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_VnProvince2025, En_VnProvince2025>(data);
        }

        // Thêm mới: Lấy trực tiếp Phường/Xã/Đặc khu theo Tỉnh/Thành phố mới.
        /// <inheritdoc />
        public async Task<List<En_VnWard2025>> GetWardsByProvince2025Async(int provinceId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/locations/2025/wards?provinceId={provinceId}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_VnWard2025, En_VnWard2025>(data);
        }

        public async Task<List<En_Department>> GetDepartmentsAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/departments", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_Department, En_Department>(data);
        }

        // Thêm mới: Lấy danh mục chức vụ phục vụ hồ sơ nhân sự và sơ đồ tổ chức 02.4.
        public async Task<List<En_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/positions", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_CompanyPosition, En_CompanyPosition>(data);
        }

        // Thêm mới: Lấy danh sách quan hệ gia đình / người phụ thuộc.
        public async Task<List<En_EmployeeFamily>> GetEmployeeFamilyAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employee-records/family?employeeId={Uri.EscapeDataString(employeeId)}&page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeFamily, En_EmployeeFamily>(data);
        }

        // Thêm mới: Thêm thành viên gia đình / người phụ thuộc.
        public async Task<int> AddEmployeeFamilyAsync(In_EmployeeFamily request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/employee-records/family", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thêm mới: Lấy danh sách tài khoản ngân hàng của nhân sự.
        public async Task<List<En_EmployeeBankAccount>> GetEmployeeBankAccountsAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employee-records/bank-accounts?employeeId={Uri.EscapeDataString(employeeId)}&page=1&pageSize=50", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeBankAccount, En_EmployeeBankAccount>(data);
        }

        // Thêm mới: Thêm tài khoản ngân hàng nhận lương.
        public async Task<int> AddEmployeeBankAccountAsync(In_EmployeeBankAccount request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/employee-records/bank-accounts", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thay đổi: Hỗ trợ lọc hợp đồng theo mã nhân sự cho tab Hợp đồng lao động.
        public Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize = 50, CancellationToken ct = default)
            => GetContractsAsync(pageSize, null, ct);

        public async Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize, string? employeeId, CancellationToken ct = default)
        {
            string url = $"api/hrm/contracts?page=1&pageSize={pageSize}";
            if (!string.IsNullOrWhiteSpace(employeeId))
                url += "&employeeId=" + Uri.EscapeDataString(employeeId.Trim());
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmploymentContract, En_EmploymentContract>(data);
        }

        // Thêm mới: Tạo hợp đồng lao động mới cho nhân sự.
        public async Task<int> CreateContractAsync(In_EmploymentContract request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/contracts", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thêm mới: Lấy danh sách giấy tờ hẹn nộp của nhân sự.
        public async Task<List<En_EmployeeRequiredDocument>> GetEmployeeRequiredDocumentsAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employee-records/required-documents?employeeId={Uri.EscapeDataString(employeeId)}&page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeRequiredDocument, En_EmployeeRequiredDocument>(data);
        }

        // Thêm mới: Thêm giấy tờ cần nộp / hẹn nộp cho nhân sự.
        public async Task<int> AddEmployeeRequiredDocumentAsync(In_EmployeeRequiredDocument request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/employee-records/required-documents", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public async Task<List<En_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/employee-records/required-documents/overdue", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeRequiredDocument, En_EmployeeRequiredDocument>(data);
        }

        // Thêm mới: Lấy danh sách phiếu đánh giá thử việc của nhân sự.
        public async Task<List<En_EmployeeProbationEvaluation>> GetEmployeeProbationEvaluationsAsync(string employeeId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/employee-records/probation-evaluations?employeeId={Uri.EscapeDataString(employeeId)}&page=1&pageSize=50", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeProbationEvaluation, En_EmployeeProbationEvaluation>(data);
        }

        // Thêm mới: Thêm phiếu đánh giá thử việc.
        public async Task<int> AddEmployeeProbationEvaluationAsync(In_EmployeeProbationEvaluation request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/employee-records/probation-evaluations", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thêm mới: Lấy danh mục loại ca (Hành chính, Part-time, Ca gãy...).
        public async Task<List<En_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/shifts/types", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_ShiftType, En_ShiftType>(data);
        }

        // Thêm mới: Lấy danh sách ca làm việc kèm các khung giờ ca gãy (segments).
        public async Task<List<En_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(shiftTypeId)
                ? "api/hrm/shifts"
                : $"api/hrm/shifts?shiftTypeId={Uri.EscapeDataString(shiftTypeId.Trim())}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            List<En_WorkShift> result = new();
            if (data.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in data.EnumerateArray())
                {
                    // Sửa: Tách thuộc tính "segments" (kiểu interface List<In_WorkShiftSegment>) trước khi ánh xạ En_WorkShift để ObjectMapper không lỗi khởi tạo interface.
                    Dictionary<string, JsonElement> scalarOnly = new(StringComparer.OrdinalIgnoreCase);
                    List<In_WorkShiftSegment> segs = new();
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        foreach (JsonProperty prop in item.EnumerateObject())
                        {
                            if (string.Equals(prop.Name, "segments", StringComparison.OrdinalIgnoreCase))
                            {
                                if (prop.Value.ValueKind == JsonValueKind.Array)
                                {
                                    foreach (JsonElement segEl in prop.Value.EnumerateArray())
                                        segs.Add(ObjectMapper.MapObjectToClass<In_WorkShiftSegment, En_WorkShiftSegment>(segEl));
                                }
                            }
                            else
                            {
                                scalarOnly[prop.Name] = prop.Value;
                            }
                        }
                    }
                    En_WorkShift shift = (En_WorkShift)ObjectMapper.MapObjectToClass<In_WorkShift, En_WorkShift>(scalarOnly);
                    shift.Segments = segs;
                    result.Add(shift);
                }
            }
            return result;
        }

        // Thêm mới: Tạo ca làm việc mới kèm danh sách khung giờ ca gãy.
        public async Task<string> CreateWorkShiftAsync(In_WorkShift shift, CancellationToken ct = default)
        {
            object payload = new
            {
                shiftId = shift.ShiftId,
                shiftCode = shift.ShiftCode,
                shiftName = shift.ShiftName,
                shiftTypeId = shift.ShiftTypeId,
                startTime = shift.StartTime,
                endTime = shift.EndTime,
                standardHours = shift.StandardHours,
                workDayCredit = shift.WorkDayCredit,
                graceLateMinutes = shift.GraceLateMinutes,
                graceEarlyMinutes = shift.GraceEarlyMinutes,
                isOvernight = shift.IsOvernight,
                nightShiftBonusRate = shift.NightShiftBonusRate,
                segments = shift.Segments.Select(s => new
                {
                    segmentOrder = s.SegmentOrder,
                    startTime = s.StartTime,
                    endTime = s.EndTime,
                    isOvernight = s.IsOvernight
                }).ToList()
            };
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/shifts", payload, requireAuth: true, allowRefreshRetry: true, ct);
            return GetStringProperty(data, "shiftId") ?? shift.ShiftId;
        }

        // Thêm mới: Lấy danh sách chế độ công WorkRegime.
        public async Task<List<En_WorkRegime>> GetWorkRegimesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/work-regimes?page=1&pageSize=50", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_WorkRegime, En_WorkRegime>(data);
        }

        // Thêm mới: Lấy danh sách phân ca nhân sự theo khoảng ngày.
        public async Task<List<En_EmployeeShiftSchedule>> GetSchedulesAsync(string? employeeId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default)
        {
            List<string> q = new();
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            if (fromDate.HasValue) q.Add("fromDate=" + Uri.EscapeDataString(fromDate.Value.ToString("yyyy-MM-dd")));
            if (toDate.HasValue) q.Add("toDate=" + Uri.EscapeDataString(toDate.Value.ToString("yyyy-MM-dd")));
            string url = q.Count > 0 ? "api/hrm/schedules?" + string.Join("&", q) : "api/hrm/schedules";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeShiftSchedule, En_EmployeeShiftSchedule>(data);
        }

        // Thêm mới: Gán lịch ca cho nhân sự.
        public async Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/schedules", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.Number && data.TryGetInt64(out long id) ? id : ExtractLongId(data);
        }

        // Thêm mới: Lấy bảng chấm công chi tiết theo nhân sự và khoảng ngày.
        public async Task<List<En_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default)
        {
            List<string> q = new();
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            if (fromDate.HasValue) q.Add("fromDate=" + Uri.EscapeDataString(fromDate.Value.ToString("yyyy-MM-dd")));
            if (toDate.HasValue) q.Add("toDate=" + Uri.EscapeDataString(toDate.Value.ToString("yyyy-MM-dd")));
            string url = q.Count > 0 ? "api/hrm/attendance?" + string.Join("&", q) : "api/hrm/attendance";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_AttendanceDetail, En_AttendanceDetail>(data);
        }

        // Thêm mới: Ghi nhận chấm công vào (Check-in).
        public async Task<long> CheckInAsync(In_AttendanceCheckRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/attendance/check-in", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.Number && data.TryGetInt64(out long id) ? id : ExtractLongId(data);
        }

        // Thêm mới: Ghi nhận chấm công ra (Check-out).
        public async Task CheckOutAsync(In_AttendanceCheckRequest request, CancellationToken ct = default)
        {
            await SendAsync(HttpMethod.Post, "api/hrm/attendance/check-out", request, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thêm mới: Lấy danh sách kỳ công để hiển thị và kiểm tra trạng thái Mở/Khóa/Đóng.
        public async Task<List<En_AttendancePeriod>> GetAttendancePeriodsAsync(int? year = null, CancellationToken ct = default)
        {
            string url = year.HasValue
                ? $"api/hrm/attendance-periods?year={year.Value}&page=1&pageSize=24"
                : "api/hrm/attendance-periods?page=1&pageSize=24";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_AttendancePeriod, En_AttendancePeriod>(data);
        }

        // Thêm mới: Khóa kỳ công để chặn ghi/duyệt chấm công và đơn từ.
        public async Task LockAttendancePeriodAsync(string periodId, string? note = null, CancellationToken ct = default)
        {
            string url = $"api/hrm/attendance-periods/{Uri.EscapeDataString(periodId)}/lock";
            if (!string.IsNullOrWhiteSpace(note)) url += "?note=" + Uri.EscapeDataString(note);
            await SendAsync(HttpMethod.Post, url, null, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thêm mới: Mở khóa kỳ công.
        public async Task UnlockAttendancePeriodAsync(string periodId, CancellationToken ct = default)
        {
            await SendAsync(HttpMethod.Post, $"api/hrm/attendance-periods/{Uri.EscapeDataString(periodId)}/unlock", null, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thay đổi: Hỗ trợ lọc đơn từ theo nhân sự, loại đơn và trạng thái.
        public Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize = 50, CancellationToken ct = default)
            => GetAttendanceRequestsAsync(pageSize, null, null, null, ct);

        public async Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize, string? employeeId, string? requestType, string? status, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            if (!string.IsNullOrWhiteSpace(requestType)) q.Add("requestType=" + Uri.EscapeDataString(requestType.Trim()));
            if (!string.IsNullOrWhiteSpace(status)) q.Add("status=" + Uri.EscapeDataString(status.Trim()));
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/attendance-requests?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_AttendanceRequest, En_AttendanceRequest>(data);
        }

        // Thêm mới: Nộp đơn từ chấm công (nghỉ phép, OT, đi muộn, về sớm, WFH, công tác, xác nhận công...).
        public async Task<long> SubmitAttendanceRequestAsync(In_AttendanceRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/attendance-requests", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractLongId(data);
        }

        // Thêm mới: Phê duyệt hoặc từ chối đơn từ (tự trừ phép năm khi duyệt đơn nghỉ phép).
        public async Task ApproveAttendanceRequestAsync(long id, bool approve, string? note = null, CancellationToken ct = default)
        {
            string url = $"api/hrm/attendance-requests/{id}/approve?approve={(approve ? "true" : "false")}";
            if (!string.IsNullOrWhiteSpace(note)) url += "&note=" + Uri.EscapeDataString(note);
            await SendAsync(HttpMethod.Post, url, null, requireAuth: true, allowRefreshRetry: true, ct);
        }

        // Thêm mới: Lấy số dư phép năm theo nhân sự và năm.
        public async Task<List<En_EmployeeLeaveBalance>> GetLeaveBalancesAsync(string? employeeId = null, int? year = null, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", "pageSize=100" };
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            if (year.HasValue) q.Add("year=" + year.Value);
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/leave-balances?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeLeaveBalance, En_EmployeeLeaveBalance>(data);
        }

        private static int ExtractIntId(JsonElement data)
        {
            if (data.ValueKind == JsonValueKind.Number && data.TryGetInt32(out int v)) return v;
            if (TryGetPropertyIgnoreCase(data, "id", out JsonElement idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.TryGetInt32(out int id)) return id;
            return 0;
        }

        private static long ExtractLongId(JsonElement data)
        {
            if (data.ValueKind == JsonValueKind.Number && data.TryGetInt64(out long v)) return v;
            if (TryGetPropertyIgnoreCase(data, "id", out JsonElement idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.TryGetInt64(out long id)) return id;
            return 0;
        }

        public async Task<List<En_PayrollPeriod>> GetPayrollPeriodsAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/periods", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_PayrollPeriod, En_PayrollPeriod>(data);
        }

        public async Task<List<En_PayrollSummary>> GetPayrollSummariesAsync(string periodId, CancellationToken ct = default)
        {
            string url = $"api/hrm/payroll?periodId={Uri.EscapeDataString(periodId)}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_PayrollSummary, En_PayrollSummary>(data);
        }

        public async Task<List<En_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, CancellationToken ct = default)
        {
            string url = $"api/hrm/kpi?periodId={Uri.EscapeDataString(periodId)}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeKpiDetail, En_EmployeeKpiDetail>(data);
        }

        
        // Thêm mới: 04.1 To-do Kanban — gọi các endpoint công việc 3 bước, đánh giá, bình luận và lịch sử.
        public async Task<List<En_TodoTask>> GetTasksAsync(string? assignedToId, string? departmentId, string? status, CancellationToken ct = default)
        {
            List<string> q = new();
            if (!string.IsNullOrWhiteSpace(assignedToId)) q.Add("assignedToId=" + Uri.EscapeDataString(assignedToId.Trim()));
            if (!string.IsNullOrWhiteSpace(departmentId)) q.Add("departmentId=" + Uri.EscapeDataString(departmentId.Trim()));
            if (!string.IsNullOrWhiteSpace(status)) q.Add("status=" + Uri.EscapeDataString(status.Trim()));
            string url = q.Count == 0 ? "api/hrm/tasks" : "api/hrm/tasks?" + string.Join("&", q);
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_TodoTask, En_TodoTask>(data);
        }

        public async Task<Guid> CreateTaskAsync(In_TodoTaskCore request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/tasks", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.String && Guid.TryParse(data.GetString(), out Guid id) ? id : Guid.Empty;
        }

        public Task TransitionTaskStageAsync(Guid taskId, In_UpdateTaskStageRequest request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/tasks/{taskId}/stage", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task EvaluateTaskAsync(Guid taskId, In_EvaluateTaskRequest request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/tasks/{taskId}/evaluate", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_TodoTaskComment>> GetTaskCommentsAsync(Guid taskId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/tasks/{taskId}/comments", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_TodoTaskComment, En_TodoTaskComment>(data);
        }

        public async Task<long> AddTaskCommentAsync(Guid taskId, In_TodoTaskComment request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/tasks/{taskId}/comments", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractLongId(data);
        }

        public async Task<List<En_TodoTaskHistory>> GetTaskHistoryAsync(Guid taskId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/tasks/{taskId}/history", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_TodoTaskHistory, En_TodoTaskHistory>(data);
        }

        // Thêm mới: 04.2 Tính lương chuẩn VN & 04.3 Đánh giá KPI.
        public Task CreatePayrollPeriodAsync(In_PayrollPeriod request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/periods", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_PayrollSummary>> CalculatePayrollAsync(In_PeriodEmployeeRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/payroll/calculate", request, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_PayrollSummary, En_PayrollSummary>(data);
        }

        public async Task<List<En_EmployeeKpiDetail>> CalculateKpiAsync(In_PeriodEmployeeRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/kpi/calculate", request, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeKpiDetail, En_EmployeeKpiDetail>(data);
        }

        // Thêm mới: 05.1 Vi phạm & Kỷ luật (loại vi phạm, biên bản, chứng cứ, khiếu nại).
        public async Task<List<En_ViolationType>> GetViolationTypesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/violations/types?page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_ViolationType, En_ViolationType>(data);
        }

        public Task CreateViolationTypeAsync(In_ViolationType request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/violations/types", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<int> CreateViolationAsync(In_EmployeeViolation request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/violations", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public Task ApproveViolationAsync(int id, bool approve, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/violations/{id}/approve?approve={(approve ? "true" : "false")}", null, requireAuth: true, allowRefreshRetry: true, ct);

        public Task DeleteViolationAsync(int id, CancellationToken ct = default)
            => SendAsync(HttpMethod.Delete, $"api/hrm/violations/{id}", null, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_EmployeeViolationEvidence>> GetViolationEvidencesAsync(int violationId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/violations/{violationId}/evidences?page=1&pageSize=50", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeViolationEvidence, En_EmployeeViolationEvidence>(data);
        }

        public async Task<int> AddViolationEvidenceAsync(int violationId, In_EmployeeViolationEvidence request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/violations/{violationId}/evidences", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public async Task<List<En_EmployeeViolationAppeal>> GetViolationAppealsAsync(int? violationId = null, string? status = null, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", "pageSize=100" };
            if (violationId.HasValue) q.Add("violationId=" + violationId.Value);
            if (!string.IsNullOrWhiteSpace(status)) q.Add("status=" + Uri.EscapeDataString(status.Trim()));
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/violations/appeals?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeViolationAppeal, En_EmployeeViolationAppeal>(data);
        }

        public async Task<int> SubmitViolationAppealAsync(In_EmployeeViolationAppeal request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/violations/appeals", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public Task StartViolationAppealReviewAsync(int appealId, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/violations/appeals/{appealId}/review", null, requireAuth: true, allowRefreshRetry: true, ct);

        public Task ResolveViolationAppealAsync(int appealId, In_ResolveAppealRequest request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/violations/appeals/{appealId}/resolve", request, requireAuth: true, allowRefreshRetry: true, ct);

        // Thêm mới: 05.2 Khen thưởng.
        public async Task<List<En_RewardType>> GetRewardTypesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/rewards/types?page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_RewardType, En_RewardType>(data);
        }

        public Task CreateRewardTypeAsync(In_RewardType request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/rewards/types", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_EmployeeReward>> GetRewardsAsync(string? employeeId = null, int pageSize = 50, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/rewards?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeReward, En_EmployeeReward>(data);
        }

        public async Task<int> CreateRewardAsync(In_EmployeeReward request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/rewards", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public Task ApproveRewardAsync(int id, bool approve, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/rewards/{id}/approve?approve={(approve ? "true" : "false")}", null, requireAuth: true, allowRefreshRetry: true, ct);

        // Thêm mới: 05.3 Hợp đồng · Tài sản · Đào tạo.
        public Task UpdateContractAsync(In_EmploymentContract request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Put, "api/hrm/contracts", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_CompanyAsset>> GetAssetsAsync(int pageSize = 50, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/assets?page=1&pageSize={pageSize}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_CompanyAsset, En_CompanyAsset>(data);
        }

        public Task CreateAssetAsync(In_CompanyAsset request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/assets", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_EmployeeAssetAssignment>> GetAssetAssignmentsAsync(string? employeeId = null, int pageSize = 50, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/assets/assignments?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeAssetAssignment, En_EmployeeAssetAssignment>(data);
        }

        public async Task<int> AssignAssetAsync(In_EmployeeAssetAssignment request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/assets/assignments", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public async Task<List<En_TrainingCourse>> GetTrainingCoursesAsync(int pageSize = 50, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/training/courses?page=1&pageSize={pageSize}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_TrainingCourse, En_TrainingCourse>(data);
        }

        public Task CreateTrainingCourseAsync(In_TrainingCourse request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/training/courses", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_TrainingEnrollment>> GetTrainingEnrollmentsAsync(string? courseId = null, string? employeeId = null, int pageSize = 50, CancellationToken ct = default)
        {
            List<string> q = new() { "page=1", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(courseId)) q.Add("courseId=" + Uri.EscapeDataString(courseId.Trim()));
            if (!string.IsNullOrWhiteSpace(employeeId)) q.Add("employeeId=" + Uri.EscapeDataString(employeeId.Trim()));
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/training/enrollments?" + string.Join("&", q), null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_TrainingEnrollment, En_TrainingEnrollment>(data);
        }

        public async Task<int> EnrollTrainingAsync(In_TrainingEnrollment request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/training/enrollments", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thêm mới: 06.1 Phân quyền Menu - API.
        public async Task<List<En_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(moduleId) ? "api/hrm/menus" : $"api/hrm/menus?moduleId={Uri.EscapeDataString(moduleId.Trim())}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_AppMenu, En_AppMenu>(data);
        }

        public Task CreateMenuAsync(In_AppMenu request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/menus", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(moduleId) ? "api/hrm/menus/endpoints" : $"api/hrm/menus/endpoints?moduleId={Uri.EscapeDataString(moduleId.Trim())}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_AppApiEndpoint, En_AppApiEndpoint>(data);
        }

        public Task CreateEndpointAsync(In_AppApiEndpoint request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/menus/endpoints", request, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_RoleInfo>> GetAllRolesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/menus/roles", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_RoleInfo, En_RoleInfo>(data);
        }

        public async Task<List<En_MenuApiMapping>> GetMenuApiMappingsAsync(string? menuId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(menuId) ? "api/hrm/menus/mappings" : $"api/hrm/menus/mappings?menuId={Uri.EscapeDataString(menuId.Trim())}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_MenuApiMapping, En_MenuApiMapping>(data);
        }

        public async Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/menus/mappings", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        public async Task<List<En_RoleMenuAccess>> GetRoleMenuGrantsAsync(string? roleId = null, string? menuId = null, CancellationToken ct = default)
        {
            List<string> q = new();
            if (!string.IsNullOrWhiteSpace(roleId)) q.Add("roleId=" + Uri.EscapeDataString(roleId.Trim()));
            if (!string.IsNullOrWhiteSpace(menuId)) q.Add("menuId=" + Uri.EscapeDataString(menuId.Trim()));
            string url = q.Count == 0 ? "api/hrm/menus/role-grants" : "api/hrm/menus/role-grants?" + string.Join("&", q);
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_RoleMenuAccess, En_RoleMenuAccess>(data);
        }

        public async Task<int> GrantRoleMenuAsync(In_RoleMenuAccess request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/menus/role-grants", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractIntId(data);
        }

        // Thêm mới: 06.2 Nhắn tin nội bộ.
        public async Task<List<En_ChatConversation>> GetChatConversationsAsync(string? employeeId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(employeeId)
                ? "api/hrm/chat/conversations"
                : $"api/hrm/chat/conversations?employeeId={Uri.EscapeDataString(employeeId.Trim())}";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_ChatConversation, En_ChatConversation>(data);
        }

        public async Task<Guid> CreateChatConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/chat/conversations", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.ValueKind == JsonValueKind.String && Guid.TryParse(data.GetString(), out Guid id) ? id : Guid.Empty;
        }

        public async Task<List<En_ChatMessage>> GetChatMessagesAsync(Guid conversationId, int limit = 80, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/chat/conversations/{conversationId}/messages?limit={limit}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_ChatMessage, En_ChatMessage>(data);
        }

        public async Task<long> SendChatMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/chat/conversations/{conversationId}/messages", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ExtractLongId(data);
        }

        public Task MarkChatReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, $"api/hrm/chat/conversations/{conversationId}/read", request, requireAuth: true, allowRefreshRetry: true, ct);

        private async Task<JsonElement> SendAsync(
            HttpMethod method,
            string relativeUrl,
            object? body,
            bool requireAuth,
            bool allowRefreshRetry,
            CancellationToken ct)
        {
            string? tokenBeforeCall = requireAuth ? _session.AccessToken : null;

            HttpResponseMessage response = await ExecuteHttpOnceAsync(method, relativeUrl, body, tokenBeforeCall, ct);

            // Tự động làm mới JWT đúng 1 lần khi nhận 401 và đã có RefreshToken.
            if (response.StatusCode == HttpStatusCode.Unauthorized && requireAuth && allowRefreshRetry && !string.IsNullOrWhiteSpace(_session.RefreshToken))
            {
                response.Dispose();
                bool refreshed = await TryRefreshTokenSafeAsync(tokenBeforeCall, ct);
                if (refreshed)
                {
                    response = await ExecuteHttpOnceAsync(method, relativeUrl, body, _session.AccessToken, ct);
                }
                else
                {
                    _session.Clear();
                    throw new HrmApiException("Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.", 401, "SESSION_EXPIRED");
                }
            }

            using (response)
            {
                string raw = await response.Content.ReadAsStringAsync(ct);
                return ParseApiEnvelope(response.StatusCode, raw);
            }
        }

        private async Task<HttpResponseMessage> ExecuteHttpOnceAsync(
            HttpMethod method,
            string relativeUrl,
            object? body,
            string? bearerToken,
            CancellationToken ct)
        {
            // Sửa: Khi gặp chuyển hướng 307/308 nâng cấp HTTP -> HTTPS trên cùng máy chủ, gửi lại request kèm Bearer token để không bị 401.
            string? jsonBody = body is not null ? JsonSerializer.Serialize(body, _jsonOptions) : null;
            Uri targetUri = Uri.TryCreate(relativeUrl, UriKind.Absolute, out Uri? abs)
                ? abs
                : new Uri(_httpClient.BaseAddress!, relativeUrl);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                using var req = new HttpRequestMessage(method, targetUri);
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                if (!string.IsNullOrWhiteSpace(bearerToken))
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

                if (jsonBody is not null)
                    req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                HttpResponseMessage response;
                try
                {
                    response = await _httpClient.SendAsync(req, ct);
                }
                catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
                {
                    throw new HrmApiException("Hết thời gian chờ phản hồi từ máy chủ API. Vui lòng kiểm tra kết nối.", 0, "TIMEOUT", ex);
                }
                catch (HttpRequestException ex)
                {
                    throw new HrmApiException($"Không thể kết nối tới máy chủ API ({_httpClient.BaseAddress}). Vui lòng kiểm tra Contellation.API đã chạy chưa.", 0, "NETWORK_ERROR", ex);
                }

                if (attempt == 0
                    && (response.StatusCode == HttpStatusCode.TemporaryRedirect || response.StatusCode == HttpStatusCode.PermanentRedirect)
                    && response.Headers.Location is Uri location)
                {
                    Uri nextUri = location.IsAbsoluteUri ? location : new Uri(targetUri, location);
                    bool isSameHostHttpsUpgrade =
                        string.Equals(targetUri.Host, nextUri.Host, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(targetUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(nextUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

                    if (isSameHostHttpsUpgrade)
                    {
                        response.Dispose();
                        targetUri = nextUri;
                        continue;
                    }
                }

                return response;
            }

            throw new HrmApiException("Máy chủ API chuyển hướng quá nhiều lần.", 0, "REDIRECT_LOOP");
        }

        private async Task<bool> TryRefreshTokenSafeAsync(string? failedToken, CancellationToken ct)
        {
            await _refreshGate.WaitAsync(ct);
            try
            {
                // Nếu một luồng song song đã làm mới token thành công trước đó thì dùng luôn token mới.
                if (!string.IsNullOrWhiteSpace(_session.AccessToken)
                    && !string.Equals(_session.AccessToken, failedToken, StringComparison.Ordinal))
                {
                    return true;
                }

                await RefreshTokenAsync(ct);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                _refreshGate.Release();
            }
        }

        private static JsonElement ParseApiEnvelope(HttpStatusCode statusCode, string rawBody)
        {
            int code = (int)statusCode;
            if (string.IsNullOrWhiteSpace(rawBody))
            {
                if (code >= 200 && code < 300)
                    return default;

                throw new HrmApiException(GetDefaultErrorMessage(statusCode), code);
            }

            try
            {
                using JsonDocument doc = JsonDocument.Parse(rawBody);
                JsonElement root = doc.RootElement.Clone();

                bool hasSuccess = TryGetPropertyIgnoreCase(root, "success", out JsonElement successElem)
                                  && (successElem.ValueKind == JsonValueKind.True || successElem.ValueKind == JsonValueKind.False);
                bool isSuccess = hasSuccess ? successElem.GetBoolean() : (code >= 200 && code < 300);

                if (!isSuccess || code < 200 || code >= 300)
                {
                    string? message = GetStringProperty(root, "message");
                    string? errorCode = GetStringProperty(root, "errorCode");

                    if (string.IsNullOrWhiteSpace(message) && TryGetPropertyIgnoreCase(root, "errors", out JsonElement errorsElem) && errorsElem.ValueKind == JsonValueKind.Array)
                    {
                        List<string> errs = new();
                        foreach (JsonElement e in errorsElem.EnumerateArray())
                        {
                            if (e.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(e.GetString()))
                                errs.Add(e.GetString()!);
                        }
                        if (errs.Count > 0)
                            message = string.Join(" ", errs);
                    }

                    throw new HrmApiException(
                        string.IsNullOrWhiteSpace(message) ? GetDefaultErrorMessage(statusCode) : message,
                        code,
                        errorCode);
                }

                return TryGetPropertyIgnoreCase(root, "data", out JsonElement dataElem) ? dataElem.Clone() : default;
            }
            catch (HrmApiException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new HrmApiException(GetDefaultErrorMessage(statusCode), code, "INVALID_JSON", ex);
            }
        }

        private static string GetDefaultErrorMessage(HttpStatusCode statusCode) => statusCode switch
        {
            HttpStatusCode.BadRequest => "Dữ liệu gửi lên không hợp lệ. Vui lòng kiểm tra lại.",
            HttpStatusCode.Unauthorized => "Tên đăng nhập hoặc mật khẩu không đúng, hoặc phiên đã hết hạn.",
            HttpStatusCode.Forbidden => "Tài khoản không có quyền truy cập chức năng hoặc phân hệ này.",
            HttpStatusCode.Locked => "Tài khoản đang bị khóa. Vui lòng liên hệ quản trị viên.",
            HttpStatusCode.TooManyRequests => "Bạn đã thử đăng nhập quá nhiều lần. Vui lòng đợi ít phút rồi thử lại.",
            HttpStatusCode.NotFound => "Không tìm thấy tài nguyên yêu cầu trên máy chủ API.",
            _ => $"Máy chủ API trả về lỗi HTTP {(int)statusCode}."
        };

        /// <summary>
        /// Ánh xạ JsonElement phản hồi đăng nhập sang En_LoginResponse bằng ObjectMapper.MapObjectToClass&lt;In_LoginResponse, En_LoginResponse&gt;,
        /// đồng thời ánh xạ thủ công các danh sách interface lồng nhau để đảm bảo đủ dữ liệu.
        /// </summary>
        private static In_LoginResponse MapLoginResponse(JsonElement data)
        {
            // Tách thuộc tính danh sách interface ('roles') trước khi gọi ObjectMapper để tránh lỗi không khởi tạo được interface trực tiếp.
            Dictionary<string, object?> flat = ToDictionaryExcluding(data, "roles", "accessibleCompanies", "allowedModules", "permissions");
            In_LoginResponse mapped = ObjectMapper.MapObjectToClass<In_LoginResponse, En_LoginResponse>(flat);

            if (mapped is En_LoginResponse concrete)
            {
                if (TryGetPropertyIgnoreCase(data, "accessibleCompanies", out JsonElement comps) && comps.ValueKind == JsonValueKind.Array)
                {
                    concrete.AccessibleCompanies = new List<En_Company>();
                    foreach (JsonElement item in comps.EnumerateArray())
                        concrete.AccessibleCompanies.Add((En_Company)ObjectMapper.MapObjectToClass<In_Company, En_Company>(item));
                }

                if (TryGetPropertyIgnoreCase(data, "allowedModules", out JsonElement mods) && mods.ValueKind == JsonValueKind.Array)
                {
                    concrete.AllowedModules = new List<string>();
                    foreach (JsonElement item in mods.EnumerateArray())
                    {
                        string? mod = item.GetString();
                        if (!string.IsNullOrWhiteSpace(mod))
                            concrete.AllowedModules.Add(mod);
                    }
                }

                if (TryGetPropertyIgnoreCase(data, "roles", out JsonElement rolesElem) && rolesElem.ValueKind == JsonValueKind.Array)
                {
                    concrete.Roles = new List<In_UserEffectiveRole>();
                    foreach (JsonElement item in rolesElem.EnumerateArray())
                        concrete.Roles.Add(ObjectMapper.MapObjectToClass<In_UserEffectiveRole, En_UserEffectiveRole>(item));
                }

                if (TryGetPropertyIgnoreCase(data, "permissions", out JsonElement permsElem) && permsElem.ValueKind == JsonValueKind.Array)
                {
                    concrete.Permissions = new List<string>();
                    foreach (JsonElement item in permsElem.EnumerateArray())
                    {
                        string? p = item.GetString();
                        if (!string.IsNullOrWhiteSpace(p))
                            concrete.Permissions.Add(p);
                    }
                }
            }

            return mapped;
        }

        private static En_UserMenuTreeNode MapMenuNode(JsonElement elem)
        {
            // Tách danh sách nút con kiểu interface ('children') rồi ánh xạ đệ quy từng nút qua ObjectMapper.
            Dictionary<string, object?> flat = ToDictionaryExcluding(elem, "children");
            var node = (En_UserMenuTreeNode)ObjectMapper.MapObjectToClass<In_UserMenuTreeNode, En_UserMenuTreeNode>(flat);
            node.Children = new List<In_UserMenuTreeNode>();

            if (TryGetPropertyIgnoreCase(elem, "children", out JsonElement childrenElem) && childrenElem.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement child in childrenElem.EnumerateArray())
                    node.Children.Add(MapMenuNode(child));
            }

            return node;
        }

        private static Dictionary<string, object?> ToDictionaryExcluding(JsonElement elem, params string[] excludedKeys)
        {
            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            if (elem.ValueKind != JsonValueKind.Object)
                return dict;

            var excluded = new HashSet<string>(excludedKeys, StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty prop in elem.EnumerateObject())
            {
                if (!excluded.Contains(prop.Name))
                    dict[prop.Name] = prop.Value;
            }
            return dict;
        }

        private static List<TClass> MapList<TInterface, TClass>(JsonElement data)
            where TClass : class, TInterface, new()
        {
            var list = new List<TClass>();
            if (data.ValueKind != JsonValueKind.Array)
                return list;

            foreach (JsonElement item in data.EnumerateArray())
                list.Add((TClass)ObjectMapper.MapObjectToClass<TInterface, TClass>(item));

            return list;
        }

        private static List<TClass> MapPagedOrArray<TInterface, TClass>(JsonElement data)
            where TClass : class, TInterface, new()
        {
            if (data.ValueKind == JsonValueKind.Array)
                return MapList<TInterface, TClass>(data);

            if (data.ValueKind == JsonValueKind.Object && TryGetPropertyIgnoreCase(data, "items", out JsonElement itemsElem) && itemsElem.ValueKind == JsonValueKind.Array)
                return MapList<TInterface, TClass>(itemsElem);

            return new List<TClass>();
        }

        private static bool TryGetPropertyIgnoreCase(JsonElement elem, string propertyName, out JsonElement value)
        {
            if (elem.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty prop in elem.EnumerateObject())
                {
                    if (string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                    {
                        value = prop.Value;
                        return true;
                    }
                }
            }

            value = default;
            return false;
        }

        private static string? GetStringProperty(JsonElement elem, string propertyName)
        {
            return TryGetPropertyIgnoreCase(elem, propertyName, out JsonElement v) && v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;
        }

        // Thêm mới: Các hàm gọi API máy chấm công, Wi-Fi nội bộ, QR đăng nhập Desktop và Kiosk chấm công.
        public async Task<List<En_AttendanceDevice>> GetAttendanceDevicesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/attendance-devices?page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_AttendanceDevice, En_AttendanceDevice>(data);
        }

        public Task CreateAttendanceDeviceAsync(In_AttendanceDevice request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/attendance-devices", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task UpdateAttendanceDeviceAsync(string id, In_AttendanceDevice request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Put, $"api/hrm/attendance-devices/{Uri.EscapeDataString(id)}", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task DeleteAttendanceDeviceAsync(string id, CancellationToken ct = default)
            => SendAsync(HttpMethod.Delete, $"api/hrm/attendance-devices/{Uri.EscapeDataString(id)}", null, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<(bool Success, string Message)> TestAttendanceDeviceAsync(string id, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/attendance-devices/{Uri.EscapeDataString(id)}/test", new { }, requireAuth: true, allowRefreshRetry: true, ct);
            bool ok = data.TryGetProperty("success", out JsonElement sEl) && sEl.ValueKind == JsonValueKind.True;
            string msg = data.TryGetProperty("message", out JsonElement mEl) ? (mEl.GetString() ?? string.Empty) : string.Empty;
            return (ok, msg);
        }

        public async Task<En_AttendanceImportLog> SyncAttendanceDeviceAsync(string id, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, $"api/hrm/attendance-devices/{Uri.EscapeDataString(id)}/sync", new { }, requireAuth: true, allowRefreshRetry: true, ct);
            return ObjectMapper.MapObjectToClass<En_AttendanceImportLog>(data);
        }

        public async Task<En_AttendanceImportLog> ImportAttendanceFileAsync(In_AttendanceFileImportRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/attendance-devices/import-file", request, requireAuth: true, allowRefreshRetry: true, ct);
            return ObjectMapper.MapObjectToClass<En_AttendanceImportLog>(data);
        }

        public async Task<List<En_AttendanceDeviceUserMap>> GetDeviceUserMapsAsync(string deviceId, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/attendance-devices/{Uri.EscapeDataString(deviceId)}/user-maps", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_AttendanceDeviceUserMap, En_AttendanceDeviceUserMap>(data);
        }

        public Task UpsertDeviceUserMapAsync(In_AttendanceDeviceUserMap request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/attendance-devices/user-maps", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task DeleteDeviceUserMapAsync(long mapId, CancellationToken ct = default)
            => SendAsync(HttpMethod.Delete, $"api/hrm/attendance-devices/user-maps/{mapId}", null, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<List<En_AttendanceImportLog>> GetAttendanceImportLogsAsync(string? deviceId = null, CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(deviceId)
                ? "api/hrm/attendance-devices/import-logs?page=1&pageSize=50"
                : $"api/hrm/attendance-devices/import-logs?deviceId={Uri.EscapeDataString(deviceId)}&page=1&pageSize=50";
            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_AttendanceImportLog, En_AttendanceImportLog>(data);
        }

        public async Task<List<En_CompanyWifiRule>> GetCompanyWifiRulesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/attendance-wifi-rules?page=1&pageSize=100", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_CompanyWifiRule, En_CompanyWifiRule>(data);
        }

        public Task CreateCompanyWifiRuleAsync(In_CompanyWifiRule request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Post, "api/hrm/attendance-wifi-rules", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task UpdateCompanyWifiRuleAsync(string id, In_CompanyWifiRule request, CancellationToken ct = default)
            => SendAsync(HttpMethod.Put, $"api/hrm/attendance-wifi-rules/{Uri.EscapeDataString(id)}", request, requireAuth: true, allowRefreshRetry: true, ct);

        public Task DeleteCompanyWifiRuleAsync(string id, CancellationToken ct = default)
            => SendAsync(HttpMethod.Delete, $"api/hrm/attendance-wifi-rules/{Uri.EscapeDataString(id)}", null, requireAuth: true, allowRefreshRetry: true, ct);

        public async Task<(string Token, string QrPayload, string QrPngBase64, int LifetimeSeconds)> CreateLoginQrAsync(string? requestedCompanyId = null, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/auth/qr/create", new En_QrLoginCreateRequest
            {
                RequestedCompanyId = requestedCompanyId,
                ClientInfo = $"Contellation.WPF/{Environment.MachineName}"
            }, requireAuth: false, allowRefreshRetry: false, ct);
            return (
                data.TryGetProperty("token", out JsonElement t) ? t.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("qrPayload", out JsonElement p) ? p.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("qrPngBase64", out JsonElement b) ? b.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("lifetimeSeconds", out JsonElement l) && l.TryGetInt32(out int sec) ? sec : 90
            );
        }

        public async Task<(string Status, In_LoginResponse? Login, string? Message)> PollLoginQrAsync(string token, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/auth/qr/{Uri.EscapeDataString(token)}/poll", null, requireAuth: false, allowRefreshRetry: false, ct);
            string status = data.TryGetProperty("status", out JsonElement s) ? s.GetString() ?? "Pending" : "Pending";
            string? msg = data.TryGetProperty("message", out JsonElement m) ? m.GetString() : null;
            In_LoginResponse? login = null;
            if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase) && data.TryGetProperty("login", out JsonElement lEl))
            {
                login = ObjectMapper.MapObjectToClass<In_LoginResponse, En_LoginResponse>(lEl);
                _session.ApplyLoginResponse(login);
            }
            return (status, login, msg);
        }

        public async Task<(string Token, string QrPayload, string QrPngBase64, int RotateAfterSeconds)> IssueCheckInQrAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/attendance-qr/issue", new { }, requireAuth: true, allowRefreshRetry: true, ct);
            return (
                data.TryGetProperty("token", out JsonElement t) ? t.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("qrPayload", out JsonElement p) ? p.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("qrPngBase64", out JsonElement b) ? b.GetString() ?? string.Empty : string.Empty,
                data.TryGetProperty("rotateAfterSeconds", out JsonElement r) && r.TryGetInt32(out int sec) ? sec : 30
            );
        }

        public async Task<string> MobileCheckInAsync(In_MobileCheckInRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/mobile-attendance/checkin", request, requireAuth: true, allowRefreshRetry: true, ct);
            return data.TryGetProperty("message", out JsonElement m) ? (m.GetString() ?? "Chấm công thành công.") : "Chấm công thành công.";
        }

        public async Task<string> KioskLoginPunchAsync(In_KioskPunchRequest request, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Post, "api/hrm/mobile-attendance/kiosk-punch", request, requireAuth: false, allowRefreshRetry: false, ct);
            if (data.TryGetProperty("punch", out JsonElement pEl) && pEl.TryGetProperty("message", out JsonElement mEl))
                return mEl.GetString() ?? "Chấm công Kiosk thành công.";
            return "Chấm công Kiosk thành công.";
        }

        public void Dispose()
        {
            _refreshGate.Dispose();
            if (_ownsHttpClient)
                _httpClient.Dispose();
        }
    }
}
