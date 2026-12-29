// Thêm mới: Bộ lưu phiên xác thực JWT thuần bộ nhớ (thread-safe) cho WPF client, giữ AccessToken, RefreshToken và phạm vi đa công ty/phân hệ.
using DTO.Authentication;
using DTO.Interfaces.Authentication;
using Systems.Interfaces;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Lưu trữ trạng thái phiên đăng nhập hiện hành trong bộ nhớ RAM.
    /// </summary>
    public sealed class HrmSessionStore : In_HrmSessionStore
    {
        private readonly object _syncLock = new();
        private string _accessToken = string.Empty;
        private string _refreshToken = string.Empty;
        private DateTime _accessTokenExpiresAtUtc;
        private Guid _userId;
        private string _username = string.Empty;
        private string? _email;
        private string? _employeeId;
        private string _activeCompanyId = "CMP_A";
        private string _activeModuleCode = "HRM";
        private List<In_Company> _accessibleCompanies = new();
        private List<string> _allowedModules = new();
        private List<In_UserEffectiveRole> _roles = new();
        private List<string> _permissions = new();

        public bool IsAuthenticated
        {
            get
            {
                lock (_syncLock)
                    return !string.IsNullOrWhiteSpace(_accessToken);
            }
        }

        public string AccessToken { get { lock (_syncLock) return _accessToken; } }
        public string RefreshToken { get { lock (_syncLock) return _refreshToken; } }
        public DateTime AccessTokenExpiresAtUtc { get { lock (_syncLock) return _accessTokenExpiresAtUtc; } }
        public Guid UserId { get { lock (_syncLock) return _userId; } }
        public string Username { get { lock (_syncLock) return _username; } }
        public string? Email { get { lock (_syncLock) return _email; } }
        public string? EmployeeId { get { lock (_syncLock) return _employeeId; } }
        public string ActiveCompanyId { get { lock (_syncLock) return _activeCompanyId; } }

        public string ActiveModuleCode
        {
            get { lock (_syncLock) return _activeModuleCode; }
            set
            {
                lock (_syncLock)
                    _activeModuleCode = string.IsNullOrWhiteSpace(value) ? "HRM" : value.Trim().ToUpperInvariant();
                SessionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public IReadOnlyList<In_Company> AccessibleCompanies { get { lock (_syncLock) return _accessibleCompanies.ToList(); } }
        public IReadOnlyList<string> AllowedModules { get { lock (_syncLock) return _allowedModules.ToList(); } }
        public IReadOnlyList<In_UserEffectiveRole> Roles { get { lock (_syncLock) return _roles.ToList(); } }
        public IReadOnlyList<string> Permissions { get { lock (_syncLock) return _permissions.ToList(); } }

        public event EventHandler? SessionChanged;

        public void ApplyLoginResponse(In_LoginResponse response, string? preferredModuleCode = null)
        {
            lock (_syncLock)
            {
                _accessToken = response.AccessToken ?? string.Empty;
                _refreshToken = response.RefreshToken ?? string.Empty;
                _accessTokenExpiresAtUtc = response.AccessTokenExpiresAtUtc;
                _userId = response.UserId;
                _username = response.Username ?? string.Empty;
                _email = response.Email;
                _employeeId = response.EmployeeId;
                _activeCompanyId = string.IsNullOrWhiteSpace(response.ActiveCompanyId) ? "CMP_A" : response.ActiveCompanyId;
                _accessibleCompanies = (response.AccessibleCompanies ?? new List<En_Company>()).Cast<In_Company>().ToList();
                _allowedModules = (response.AllowedModules ?? new List<string>())
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Select(m => m.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                _roles = response.Roles?.ToList() ?? new List<In_UserEffectiveRole>();
                _permissions = response.Permissions?.ToList() ?? new List<string>();

                if (!string.IsNullOrWhiteSpace(preferredModuleCode)
                    && _allowedModules.Any(m => string.Equals(m, preferredModuleCode, StringComparison.OrdinalIgnoreCase)))
                {
                    _activeModuleCode = preferredModuleCode.Trim().ToUpperInvariant();
                }
                else if (_allowedModules.Count > 0)
                {
                    _activeModuleCode = _allowedModules[0];
                }
                else
                {
                    _activeModuleCode = "HRM";
                }
            }

            SessionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UpdateAccessibleCompanies(string activeCompanyId, IReadOnlyList<En_Company> companies)
        {
            lock (_syncLock)
            {
                if (!string.IsNullOrWhiteSpace(activeCompanyId))
                    _activeCompanyId = activeCompanyId;
                _accessibleCompanies = companies.Cast<In_Company>().ToList();
            }

            SessionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UpdateAllowedModules(IReadOnlyList<En_AppModule> modules)
        {
            lock (_syncLock)
            {
                List<string> codes = modules
                    .Where(m => m.IsActive && !string.IsNullOrWhiteSpace(m.ModuleCode))
                    .Select(m => m.ModuleCode.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (codes.Count > 0)
                {
                    _allowedModules = codes;
                    if (!_allowedModules.Contains(_activeModuleCode, StringComparer.OrdinalIgnoreCase))
                        _activeModuleCode = _allowedModules[0];
                }
            }

            SessionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            lock (_syncLock)
            {
                _accessToken = string.Empty;
                _refreshToken = string.Empty;
                _accessTokenExpiresAtUtc = DateTime.MinValue;
                _userId = Guid.Empty;
                _username = string.Empty;
                _email = null;
                _employeeId = null;
                _activeCompanyId = "CMP_A";
                _activeModuleCode = "HRM";
                _accessibleCompanies.Clear();
                _allowedModules.Clear();
                _roles.Clear();
                _permissions.Clear();
            }

            SessionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
