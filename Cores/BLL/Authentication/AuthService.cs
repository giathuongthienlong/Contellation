// Thay đổi: Bổ sung nạp phạm vi đa công ty (fn_UserVisibleCompanies), phân quyền module (HRM/CRM) khi đăng nhập, chuyển đổi công ty và cache quyền ngắn hạn.
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using BLL.Interfaces.Caching;
using DAL.Interfaces;
using DAL.Interfaces.UM;
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.Configs;

namespace BLL.Authentication
{
    public sealed class AuthService : In_AuthService
    {
        private readonly In_UserManagementRepository _repo;
        private readonly In_CompanyModuleRepository _companyModuleRepo;
        private readonly In_HrmJwtService _jwtService;
        private readonly In_JwtOptions _jwtOptions;
        private readonly In_CacheService _cache;

        public AuthService(
            In_UserManagementRepository repo,
            In_CompanyModuleRepository companyModuleRepo,
            In_HrmJwtService jwtService,
            In_JwtOptions jwtOptions,
            In_CacheService cache)
        {
            _repo = repo;
            _companyModuleRepo = companyModuleRepo;
            _jwtService = jwtService;
            _jwtOptions = jwtOptions;
            _cache = cache;
        }

        public async Task<In_LoginResponse> LoginAsync(In_Login request, string? ipAddress, string? userAgent, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);

            string userKey = request.UsernameOrEmail.Trim();
            In_UserCredentialRecord? cred = await _repo.GetCredentialByUsernameOrEmailAsync(userKey, ct).ConfigureAwait(false);
            byte[]? computedHash = cred is null
                ? null
                : HrmSecurityHelper.ComputePbkdf2(request.Password, cred.PasswordSalt, cred.PasswordIterations);

            var (success, errorCode, message, userData) = await _repo
                .ExecuteLoginAsync(userKey, computedHash, ipAddress, userAgent, ct)
                .ConfigureAwait(false);

            if (!success || userData is null)
                throw new HrmBusinessException(message ?? "Đăng nhập thất bại.", 401, errorCode ?? "LOGIN_FAILED");

            return await IssueLoginResponseAsync(
                userData.UserId,
                userData.Username,
                userData.Email,
                userData.EmployeeId,
                userData.MustChangePassword,
                preferredCompanyId: null,
                ipAddress,
                ct).ConfigureAwait(false);
        }

        public async Task<In_LoginResponse> RefreshTokenAsync(In_RefreshTokenRequest request, string? ipAddress, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);

            byte[] oldHash = HrmSecurityHelper.HashRefreshToken(request.RefreshToken);
            var session = await _repo.FindActiveSessionByTokenHashAsync(oldHash, ct).ConfigureAwait(false);
            if (session is null)
                throw new HrmBusinessException("Phiên đăng nhập không hợp lệ hoặc đã hết hạn.", 401, "INVALID_REFRESH_TOKEN");

            // Xoay vòng Refresh Token (Refresh-Token Rotation): thu hồi ngay token cũ trước khi phát hành cặp mới.
            await _repo.RevokeSessionAsync(oldHash, "Rotated", ct).ConfigureAwait(false);

            return await IssueLoginResponseAsync(
                session.Value.UserId,
                session.Value.Username,
                null,
                session.Value.EmployeeId,
                mustChangePassword: false,
                preferredCompanyId: null,
                ipAddress,
                ct).ConfigureAwait(false);
        }

        public async Task LogoutAsync(In_RefreshTokenRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            byte[] hash = HrmSecurityHelper.HashRefreshToken(request.RefreshToken);
            await _repo.RevokeSessionAsync(hash, "UserLogout", ct).ConfigureAwait(false);
        }

        public async Task<In_LoginResponse> SwitchCompanyAsync(HrmJwtPrincipal principal, In_SwitchCompanyRequest request, string? ipAddress, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            List<En_Company> companies = await GetAccessibleCompaniesAsync(principal.UserId, ct).ConfigureAwait(false);
            if (!companies.Any(c => string.Equals(c.Id, request.CompanyId, StringComparison.OrdinalIgnoreCase)))
                throw new HrmBusinessException("Bạn không có quyền truy cập công ty này.", 403, "COMPANY_FORBIDDEN");

            return await IssueLoginResponseAsync(
                principal.UserId,
                principal.Username,
                null,
                principal.EmployeeId,
                mustChangePassword: false,
                preferredCompanyId: request.CompanyId,
                ipAddress,
                ct).ConfigureAwait(false);
        }

        public Task<List<En_Company>> GetAccessibleCompaniesAsync(Guid userId, CancellationToken ct = default)
            => _cache.GetOrCreateAsync(
                $"auth:companies:{userId}",
                () => _companyModuleRepo.GetUserAccessibleCompaniesAsync(userId, ct),
                TimeSpan.FromMinutes(2));

        public Task<List<En_AppModule>> GetAllowedModulesAsync(Guid userId, string? companyId = null, CancellationToken ct = default)
            => _cache.GetOrCreateAsync(
                $"auth:modules:{userId}:{companyId ?? "all"}",
                () => _companyModuleRepo.GetUserAllowedModulesAsync(userId, companyId, ct),
                TimeSpan.FromMinutes(2));

        public Task<In_UserPermissionCheck> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default)
            => _cache.GetOrCreateAsync(
                $"auth:perm:{userId}:{permissionCode}:{departmentScopeId ?? "any"}",
                () => _repo.CheckPermissionAsync(userId, permissionCode, departmentScopeId, ct),
                TimeSpan.FromSeconds(60));

        public async Task<(List<In_UserEffectiveRole> Roles, List<string> Permissions)> GetMyRolesAndPermissionsAsync(Guid userId, CancellationToken ct = default)
        {
            List<In_UserEffectiveRole> roles = await _repo.GetUserEffectiveSqlRolesAsync(userId, ct).ConfigureAwait(false);
            List<string> perms = await _repo.GetUserEffectivePermissionsAsync(userId, ct).ConfigureAwait(false);
            return (roles, perms);
        }

        public async Task<Guid> CreateUserAsync(In_CreateUserRequest request, string? createdBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            (byte[] hash, byte[] salt, int iterations) = HrmSecurityHelper.HashPassword(request.Password);
            var dto = new En_CreateUserRequest
            {
                Username = request.Username,
                Email = request.Email,
                Password = request.Password,
                EmployeeId = request.EmployeeId,
                RoleId = request.RoleId,
                DepartmentScopeId = request.DepartmentScopeId
            };
            return await _repo.CreateUserAsync(dto, hash, salt, iterations, createdBy, ct).ConfigureAwait(false);
        }

        public async Task SyncUserToSqlRoleAsync(In_UserRoleSync request, Guid? actorUserId, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.SyncUserToSqlRoleAsync(request.UserId, request.RoleId, request.Action, actorUserId, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix($"auth:perm:{request.UserId}");
            _cache.RemoveByPrefix($"auth:modules:{request.UserId}");
        }

        // Thêm mới: Cấp JWT + RefreshToken cho phiên đăng nhập bằng mã QR đã được ứng dụng Mobile phê duyệt, áp dụng đầy đủ quy tắc đa công ty.
        public Task<In_LoginResponse> IssueLoginForApprovedQrAsync(Guid userId, string username, string? employeeId, string? preferredCompanyId, string? ipAddress, CancellationToken ct = default)
            => IssueLoginResponseAsync(userId, username, null, employeeId, mustChangePassword: false, preferredCompanyId, ipAddress, ct);

        private async Task<In_LoginResponse> IssueLoginResponseAsync(
            Guid userId,
            string username,
            string? email,
            string? employeeId,
            bool mustChangePassword,
            string? preferredCompanyId,
            string? ipAddress,
            CancellationToken ct)
        {
            List<In_UserEffectiveRole> roles = await _repo.GetUserEffectiveSqlRolesAsync(userId, ct).ConfigureAwait(false);
            List<string> permissions = await _repo.GetUserEffectivePermissionsAsync(userId, ct).ConfigureAwait(false);
            List<En_Company> companies = await GetAccessibleCompaniesAsync(userId, ct).ConfigureAwait(false);

            string activeCompanyId = !string.IsNullOrWhiteSpace(preferredCompanyId)
                ? preferredCompanyId
                : (companies.FirstOrDefault(c => c.IsDefault)?.Id ?? companies.FirstOrDefault()?.Id ?? "CMP_A");

            List<string> allowedCompanyIds = companies.Count > 0
                ? companies.Select(c => c.Id).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                : new List<string> { activeCompanyId };

            List<En_AppModule> modules = await GetAllowedModulesAsync(userId, activeCompanyId, ct).ConfigureAwait(false);
            List<string> allowedModuleCodes = modules.Select(m => m.ModuleCode).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var (accessToken, accessExp) = _jwtService.GenerateAccessToken(
                userId,
                username,
                employeeId,
                roles.Select(r => r.RoleCode),
                activeCompanyId,
                allowedCompanyIds,
                allowedModuleCodes);

            var (refreshToken, refreshHash) = HrmSecurityHelper.GenerateRefreshToken();
            DateTime refreshExp = DateTime.UtcNow.AddDays(Math.Max(1, _jwtOptions.RefreshTokenDays));
            await _repo.SaveRefreshSessionAsync(userId, refreshHash, null, ipAddress, refreshExp, ct).ConfigureAwait(false);

            return new En_LoginResponse
            {
                UserId = userId,
                Username = username,
                Email = email,
                EmployeeId = employeeId,
                MustChangePassword = mustChangePassword,
                AccessToken = accessToken,
                AccessTokenExpiresAtUtc = accessExp,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAtUtc = refreshExp,
                ActiveCompanyId = activeCompanyId,
                AccessibleCompanies = companies,
                AllowedModules = allowedModuleCodes,
                Roles = roles,
                Permissions = permissions
            };
        }
    }
}
