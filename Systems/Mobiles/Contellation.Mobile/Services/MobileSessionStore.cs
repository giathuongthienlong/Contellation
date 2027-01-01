// Thêm mới: Bộ lưu trạng thái phiên đăng nhập hiện tại trên ứng dụng di động (JWT, công ty, thông tin nhân sự).
using DTO.Authentication;
using DTO.HRM;

namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Lưu thông tin phiên làm việc hiện tại của người dùng trên ứng dụng di động.
    /// </summary>
    public sealed class MobileSessionStore
    {
        private const string PrefApiBaseUrlKey = "Contellation.Mobile.ApiBaseUrl";
        private const string PrefCompanyIdKey = "Contellation.Mobile.CompanyId";

        /// <summary>URL gốc của Contellation.API (mặc định 10.0.2.2:5000 cho Android Emulator).</summary>
        public string ApiBaseUrl
        {
            // Sửa: Windows và Mac Catalyst kết nối API cùng máy qua localhost; Android vẫn dùng địa chỉ giả lập.
#if WINDOWS || MACCATALYST
            get => Preferences.Default.Get(PrefApiBaseUrlKey, "http://localhost:5108");
#elif IOS
            // iOS Simulator truy cập máy Mac qua localhost.
            get => Preferences.Default.Get(PrefApiBaseUrlKey, "http://localhost:5108");
#else
            get => Preferences.Default.Get(PrefApiBaseUrlKey, "http://10.0.2.2:5000");
#endif
            set => Preferences.Default.Set(PrefApiBaseUrlKey, value.Trim().TrimEnd('/'));
        }

        /// <summary>Mã công ty được chọn gần nhất.</summary>
        public string PreferredCompanyId
        {
            get => Preferences.Default.Get(PrefCompanyIdKey, "CMP_A");
            set => Preferences.Default.Set(PrefCompanyIdKey, value.Trim());
        }

        public string? AccessToken { get; private set; }
        public string? RefreshToken { get; private set; }
        public Guid UserId { get; private set; }
        public string Username { get; private set; } = string.Empty;
        public string? EmployeeId { get; private set; }
        public string ActiveCompanyId { get; private set; } = string.Empty;
        public List<En_Company> AccessibleCompanies { get; private set; } = new();
        public List<string> RoleCodes { get; private set; } = new();
        public List<string> Permissions { get; private set; } = new();

        public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

        /// <summary>Kiểm tra tài khoản hiện tại có quyền quản lý phân công công việc hay không.</summary>
        public bool CanAssignTasks =>
            Permissions.Any(p => string.Equals(p, "HRM.Task.Assign", StringComparison.OrdinalIgnoreCase)) ||
            RoleCodes.Any(r => r.Contains("Admin", StringComparison.OrdinalIgnoreCase) || r.Contains("Manager", StringComparison.OrdinalIgnoreCase));

        /// <summary>Cập nhật phiên sau khi đăng nhập hoặc đổi công ty thành công.</summary>
        public void SetSession(En_LoginResponse response, List<string>? roleCodes = null)
        {
            AccessToken = response.AccessToken;
            RefreshToken = response.RefreshToken;
            UserId = response.UserId;
            Username = response.Username;
            EmployeeId = response.EmployeeId;
            ActiveCompanyId = response.ActiveCompanyId;
            AccessibleCompanies = response.AccessibleCompanies ?? new List<En_Company>();
            RoleCodes = roleCodes ?? response.Roles?.Select(r => r.RoleCode).ToList() ?? new List<string>();
            Permissions = response.Permissions ?? new List<string>();

            if (!string.IsNullOrWhiteSpace(response.ActiveCompanyId))
            {
                PreferredCompanyId = response.ActiveCompanyId;
            }
        }

        /// <summary>Xóa sạch phiên khi đăng xuất.</summary>
        public void Clear()
        {
            AccessToken = null;
            RefreshToken = null;
            UserId = Guid.Empty;
            Username = string.Empty;
            EmployeeId = null;
            ActiveCompanyId = string.Empty;
            AccessibleCompanies = new List<En_Company>();
            RoleCodes = new List<string>();
            Permissions = new List<string>();
        }
    }
}
