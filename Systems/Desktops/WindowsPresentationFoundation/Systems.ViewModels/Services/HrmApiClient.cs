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
                _httpClient = new HttpClient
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

        public async Task<List<En_EmployeeProfile>> GetEmployeesAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/employees", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_EmployeeProfile, En_EmployeeProfile>(data);
        }

        public async Task<List<En_AttendanceDetail>> GetAttendanceAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default)
        {
            List<string> qs = new();
            if (fromDate.HasValue) qs.Add($"fromDate={Uri.EscapeDataString(fromDate.Value.ToString("yyyy-MM-dd"))}");
            if (toDate.HasValue) qs.Add($"toDate={Uri.EscapeDataString(toDate.Value.ToString("yyyy-MM-dd"))}");
            string url = qs.Count == 0 ? "api/hrm/attendance" : "api/hrm/attendance?" + string.Join("&", qs);

            JsonElement data = await SendAsync(HttpMethod.Get, url, null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapList<In_AttendanceDetail, En_AttendanceDetail>(data);
        }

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

        public async Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize = 50, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/attendance-requests?page=1&pageSize={pageSize}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_AttendanceRequest, En_AttendanceRequest>(data);
        }

        public async Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize = 50, CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, $"api/hrm/contracts?page=1&pageSize={pageSize}", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmploymentContract, En_EmploymentContract>(data);
        }

        public async Task<List<En_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(CancellationToken ct = default)
        {
            JsonElement data = await SendAsync(HttpMethod.Get, "api/hrm/employee-records/required-documents/overdue", null, requireAuth: true, allowRefreshRetry: true, ct);
            return MapPagedOrArray<In_EmployeeRequiredDocument, En_EmployeeRequiredDocument>(data);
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
            using var req = new HttpRequestMessage(method, relativeUrl);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrWhiteSpace(bearerToken))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            if (body is not null)
            {
                string json = JsonSerializer.Serialize(body, _jsonOptions);
                req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            try
            {
                return await _httpClient.SendAsync(req, ct);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new HrmApiException("Hết thời gian chờ phản hồi từ máy chủ API. Vui lòng kiểm tra kết nối.", 0, "TIMEOUT", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new HrmApiException($"Không thể kết nối tới máy chủ API ({_httpClient.BaseAddress}). Vui lòng kiểm tra Contellation.API đã chạy chưa.", 0, "NETWORK_ERROR", ex);
            }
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

        public void Dispose()
        {
            _refreshGate.Dispose();
            if (_ownsHttpClient)
                _httpClient.Dispose();
        }
    }
}
