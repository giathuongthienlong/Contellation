// Thêm mới: Dịch vụ gọi Contellation.API cho ứng dụng Mobile, tái sử dụng HttpConnect của Contellation.Genaral và các DTO dùng chung.
using Contellation.Genaral.Https;
using Contellation.General.Interfaces.Https;
using DTO.Authentication;
using DTO.HRM;
using System.Text.Json;

namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Client gọi API HRM trên di động qua <see cref="In_HttpConnect"/> (Contellation.Genaral.Https).
    /// Luôn gửi payload dạng object và chuyển kết quả JSON về DTO lớp En_* dùng chung.
    /// </summary>
    public sealed class MobileHrmApiClient
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly MobileSessionStore _session;

        public MobileHrmApiClient(MobileSessionStore session)
        {
            _session = session;
        }

        private In_HttpConnect CreateHttp()
        {
            string baseUrl = _session.ApiBaseUrl.TrimEnd('/') + "/";
            return new HttpConnect(baseUrl);
        }

        private static string BuildUrl(string relativePath)
            => relativePath.TrimStart('/');

        private static T DeserializeData<T>(En_MobileApiEnvelope? envelope, string defaultError)
        {
            if (envelope == null)
            {
                throw new InvalidOperationException(defaultError);
            }

            if (!envelope.Success)
            {
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(envelope.Message) ? defaultError : envelope.Message);
            }

            if (!envelope.Data.HasValue || envelope.Data.Value.ValueKind == JsonValueKind.Null)
            {
                return default!;
            }

            T? result = envelope.Data.Value.Deserialize<T>(JsonOptions);
            return result!;
        }

        private static (En_LoginResponse Response, List<string> RoleCodes) ParseLoginResponse(En_MobileApiEnvelope? envelope, string defaultError)
        {
            if (envelope == null || !envelope.Success || !envelope.Data.HasValue || envelope.Data.Value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException(envelope?.Message ?? defaultError);
            }

            JsonElement root = envelope.Data.Value;
            En_LoginResponse response = new()
            {
                UserId = root.TryGetProperty("userId", out JsonElement uid) && uid.TryGetGuid(out Guid g) ? g : Guid.Empty,
                Username = root.TryGetProperty("username", out JsonElement u) ? u.GetString() ?? string.Empty : string.Empty,
                Email = root.TryGetProperty("email", out JsonElement em) ? em.GetString() : null,
                EmployeeId = root.TryGetProperty("employeeId", out JsonElement eid) ? eid.GetString() : null,
                AccessToken = root.TryGetProperty("accessToken", out JsonElement at) ? at.GetString() ?? string.Empty : string.Empty,
                RefreshToken = root.TryGetProperty("refreshToken", out JsonElement rt) ? rt.GetString() ?? string.Empty : string.Empty,
                ActiveCompanyId = root.TryGetProperty("activeCompanyId", out JsonElement cid) ? cid.GetString() ?? "CMP_A" : "CMP_A",
                AccessibleCompanies = root.TryGetProperty("accessibleCompanies", out JsonElement comps)
                    ? comps.Deserialize<List<En_Company>>(JsonOptions) ?? new List<En_Company>()
                    : new List<En_Company>(),
                AllowedModules = root.TryGetProperty("allowedModules", out JsonElement mods)
                    ? mods.Deserialize<List<string>>(JsonOptions) ?? new List<string>()
                    : new List<string>(),
                Permissions = root.TryGetProperty("permissions", out JsonElement perms)
                    ? perms.Deserialize<List<string>>(JsonOptions) ?? new List<string>()
                    : new List<string>()
            };

            List<string> roleCodes = new();
            if (root.TryGetProperty("roles", out JsonElement rolesEl) && rolesEl.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in rolesEl.EnumerateArray())
                {
                    if (item.TryGetProperty("roleCode", out JsonElement rc) && !string.IsNullOrWhiteSpace(rc.GetString()))
                    {
                        roleCodes.Add(rc.GetString()!);
                    }
                }
            }

            return (response, roleCodes);
        }

        /// <summary>Đăng nhập bằng tài khoản, mật khẩu và tự chuyển sang công ty được chọn nếu khác mặc định.</summary>
        public async Task<En_LoginResponse> LoginAsync(string username, string password, string? companyId, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_Login
            {
                UsernameOrEmail = username.Trim(),
                Password = password,
                DeviceInfo = $"Contellation.Mobile ({DeviceInfo.Current.Platform})"
            };

            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl("api/hrm/auth/login"), payload, _cancellationToken: ct);
            (En_LoginResponse login, List<string> roleCodes) = ParseLoginResponse(env, "Đăng nhập không thành công.");
            _session.SetSession(login, roleCodes);

            if (!string.IsNullOrWhiteSpace(companyId) &&
                !string.Equals(login.ActiveCompanyId, companyId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                object switchPayload = new En_SwitchCompanyRequest { CompanyId = companyId.Trim() };
                En_MobileApiEnvelope? swEnv = await http.PostAsync<object, En_MobileApiEnvelope>(
                    BuildUrl("api/hrm/auth/switch-company"), switchPayload, _bearerToken: login.AccessToken, _cancellationToken: ct);
                (En_LoginResponse switched, List<string> swRoles) = ParseLoginResponse(swEnv, "Không chuyển được sang công ty đã chọn.");
                _session.SetSession(switched, swRoles.Count > 0 ? swRoles : roleCodes);
                return switched;
            }

            return login;
        }

        /// <summary>Phê duyệt mã QR đăng nhập hiển thị trên ứng dụng Desktop WPF (tính năng A3).</summary>
        public async Task<string> ApproveDesktopQrLoginAsync(string qrPayloadOrToken, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_QrApproveRequest
            {
                Token = qrPayloadOrToken.Trim()
            };

            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl("api/hrm/auth/qr/approve"), payload, _bearerToken: _session.AccessToken, _cancellationToken: ct);

            if (env == null || !env.Success)
            {
                throw new InvalidOperationException(env?.Message ?? "Phê duyệt đăng nhập QR thất bại.");
            }

            return env.Message ?? "Đã phê duyệt đăng nhập Desktop thành công.";
        }

        /// <summary>Chấm công qua mã QR động trên Desktop hoặc qua Wi-Fi nội bộ công ty.</summary>
        public async Task<string> CheckInAsync(En_MobileCheckInRequest request, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl("api/hrm/mobile-attendance/checkin"), request, _bearerToken: _session.AccessToken, _cancellationToken: ct);

            if (env == null || !env.Success)
            {
                throw new InvalidOperationException(env?.Message ?? "Chấm công không thành công.");
            }

            return env.Message ?? "Chấm công thành công.";
        }

        /// <summary>Lấy thông tin cá nhân, số ngày phép năm còn lại và số ngày công đã chấm trong tháng.</summary>
        public async Task<En_MobileAttendanceSummary> GetMySummaryAsync(CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl("api/hrm/mobile-attendance/summary"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<En_MobileAttendanceSummary>(env, "Không tải được thông tin cá nhân.");
        }

        /// <summary>Lấy danh sách vi phạm của nhân sự.</summary>
        public async Task<List<En_EmployeeViolation>> GetViolationsAsync(string? employeeId = null, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            string query = string.IsNullOrWhiteSpace(employeeId) ? string.Empty : $"?employeeId={Uri.EscapeDataString(employeeId)}";
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/violations{query}"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_EmployeeViolation>>(env, "Không tải được danh sách vi phạm.") ?? new List<En_EmployeeViolation>();
        }

        /// <summary>Lấy danh sách khen thưởng của nhân sự.</summary>
        public async Task<List<En_EmployeeReward>> GetRewardsAsync(string? employeeId = null, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            string query = string.IsNullOrWhiteSpace(employeeId) ? string.Empty : $"?employeeId={Uri.EscapeDataString(employeeId)}";
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/rewards{query}"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_EmployeeReward>>(env, "Không tải được danh sách khen thưởng.") ?? new List<En_EmployeeReward>();
        }

        /// <summary>Lấy danh sách công việc được giao (Bảng theo dõi công việc).</summary>
        public async Task<List<En_TodoTask>> GetTasksAsync(string? assignedToId = null, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            string query = string.IsNullOrWhiteSpace(assignedToId) ? string.Empty : $"?assignedToId={Uri.EscapeDataString(assignedToId)}";
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/tasks{query}"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_TodoTask>>(env, "Không tải được danh sách công việc.") ?? new List<En_TodoTask>();
        }

        /// <summary>Chuyển bước xử lý công việc (InProgress / Testing / Done).</summary>
        public async Task<string> TransitionTaskStageAsync(Guid taskId, string targetStatus, string? note, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_UpdateTaskStageRequest
            {
                TargetStatus = targetStatus,
                ChangedByEmployeeId = _session.EmployeeId ?? _session.Username,
                Note = note
            };

            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/tasks/{taskId}/stage"), payload, _bearerToken: _session.AccessToken, _cancellationToken: ct);

            if (env == null || !env.Success)
            {
                throw new InvalidOperationException(env?.Message ?? "Không chuyển được trạng thái công việc.");
            }

            return env.Message ?? "Đã cập nhật trạng thái công việc.";
        }

        /// <summary>Phân công công việc mới (dành cho cấp quản lý).</summary>
        public async Task<string> CreateTaskAsync(En_CreateTodoTaskRequest request, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl("api/hrm/tasks"), request, _bearerToken: _session.AccessToken, _cancellationToken: ct);

            if (env == null || !env.Success)
            {
                throw new InvalidOperationException(env?.Message ?? "Không giao được công việc.");
            }

            return env.Message ?? "Giao công việc thành công.";
        }

        // Thêm mới: Các phương thức gọi API Nhắn tin nội bộ (06.2) dùng chung với Desktop WPF.

        /// <summary>Lấy danh sách hội thoại nội bộ kèm số tin chưa đọc và tin nhắn mới nhất.</summary>
        public async Task<List<En_ChatConversationSummary>> GetChatConversationSummariesAsync(CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl("api/hrm/chat/conversations/summaries"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_ChatConversationSummary>>(env, "Không tải được danh sách hội thoại.") ?? new List<En_ChatConversationSummary>();
        }

        /// <summary>Lấy danh sách tin nhắn trong một hội thoại (tối đa <paramref name="limit"/> tin mới nhất).</summary>
        public async Task<List<En_ChatMessage>> GetChatMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/chat/conversations/{conversationId}/messages?limit={limit}"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_ChatMessage>>(env, "Không tải được tin nhắn.") ?? new List<En_ChatMessage>();
        }

        /// <summary>Gửi tin nhắn mới trong một hội thoại.</summary>
        public async Task<long> SendChatMessageAsync(Guid conversationId, string content, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_SendMessageRequest
            {
                SenderEmployeeId = _session.EmployeeId ?? _session.Username,
                MessageType = "Text",
                Content = content.Trim()
            };

            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/chat/conversations/{conversationId}/messages"), payload, _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<long>(env, "Không gửi được tin nhắn.");
        }

        /// <summary>Đánh dấu đã đọc một tin nhắn để cập nhật số tin chưa đọc.</summary>
        public async Task MarkChatMessageReadAsync(Guid conversationId, long messageId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_session.EmployeeId))
            {
                return;
            }

            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_MarkMessageReadRequest
            {
                MessageId = messageId,
                IdEmployee = _session.EmployeeId
            };

            await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl($"api/hrm/chat/conversations/{conversationId}/read"), payload, _bearerToken: _session.AccessToken, _cancellationToken: ct);
        }

        /// <summary>Tạo hội thoại 1:1 (Direct) hoặc nhóm (Group) mới trong phạm vi công ty.</summary>
        public async Task<Guid> CreateChatConversationAsync(string conversationType, string title, List<string> participantEmployeeIds, CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            object payload = new En_CreateConversationRequest
            {
                ConversationType = conversationType,
                Title = title.Trim(),
                CreatedBy = _session.EmployeeId ?? _session.Username,
                ParticipantEmployeeIds = participantEmployeeIds
            };

            En_MobileApiEnvelope? env = await http.PostAsync<object, En_MobileApiEnvelope>(
                BuildUrl("api/hrm/chat/conversations"), payload, _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<Guid>(env, "Không tạo được cuộc hội thoại mới.");
        }

        /// <summary>Lấy danh sách nhân sự trong công ty để chọn người nhận việc khi phân công.</summary>
        public async Task<List<En_EmployeeProfile>> GetEmployeesAsync(CancellationToken ct = default)
        {
            using HttpConnect http = (HttpConnect)CreateHttp();
            En_MobileApiEnvelope? env = await http.GetAsync<En_MobileApiEnvelope>(
                BuildUrl("api/hrm/employees"), _bearerToken: _session.AccessToken, _cancellationToken: ct);
            return DeserializeData<List<En_EmployeeProfile>>(env, "Không tải được danh sách nhân sự.") ?? new List<En_EmployeeProfile>();
        }
    }
}
