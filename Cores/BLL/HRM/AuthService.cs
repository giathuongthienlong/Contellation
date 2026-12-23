// Thêm mới: Dịch vụ nghiệp vụ xác thực, phát hành/làm mới JWT, kiểm tra quyền và đồng bộ SQL Server Role.
using DAL.HRM;
using DTO.HRM;

namespace BLL.HRM
{
    public interface In_AuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress, string? userAgent, CancellationToken ct = default);
        Task<LoginResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, string? ipAddress, CancellationToken ct = default);
        Task LogoutAsync(RefreshTokenRequestDto request, CancellationToken ct = default);
        Task<UserPermissionCheckDto> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default);
        Task<(List<UserEffectiveRoleDto> Roles, List<string> Permissions)> GetMyRolesAndPermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<Guid> CreateUserAsync(CreateUserRequestDto request, string? createdBy, CancellationToken ct = default);
        Task SyncUserToSqlRoleAsync(UserRoleSyncDto request, Guid? actorUserId, CancellationToken ct = default);
    }

    public sealed class AuthService : In_AuthService
    {
        private readonly In_UserManagementRepository _repo;
        private readonly In_HrmJwtService _jwt;
        private readonly HrmJwtOptions _jwtOptions;

        public AuthService(In_UserManagementRepository repo, In_HrmJwtService jwt, HrmJwtOptions jwtOptions)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _jwt = jwt ?? throw new ArgumentNullException(nameof(jwt));
            _jwtOptions = jwtOptions ?? throw new ArgumentNullException(nameof(jwtOptions));
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress, string? userAgent, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);

            // Tính lại PBKDF2-HMAC-SHA512 bằng salt của tài khoản để truyền vào sp_LoginUser đối chiếu và ghi LoginAuditLogs.
            UserCredentialRecordDto? cred = await _repo.GetCredentialByUsernameOrEmailAsync(request.UsernameOrEmail.Trim(), ct).ConfigureAwait(false);
            byte[]? computedHash = cred is not null
                ? HrmSecurityHelper.ComputePbkdf2(request.Password, cred.PasswordSalt, cred.PasswordIterations)
                : null;

            var (success, errorCode, message, userData) = await _repo.ExecuteLoginAsync(
                request.UsernameOrEmail.Trim(), computedHash, ipAddress, userAgent, ct).ConfigureAwait(false);

            if (!success || userData is null)
            {
                int status = string.Equals(errorCode, "ACCOUNT_LOCKED", StringComparison.OrdinalIgnoreCase) ? 423 : 401;
                throw new HrmBusinessException(message ?? "Đăng nhập thất bại.", status, errorCode ?? "UNAUTHORIZED");
            }

            (string accessToken, DateTime accessExp) = _jwt.GenerateAccessToken(
                userData.UserId, userData.Username, userData.EmployeeId, userData.Roles.Select(r => r.RoleCode));
            (string refreshToken, byte[] refreshHash) = HrmSecurityHelper.GenerateRefreshToken();
            DateTime refreshExp = DateTime.UtcNow.AddDays(Math.Max(1, _jwtOptions.RefreshTokenDays));

            await _repo.SaveRefreshSessionAsync(userData.UserId, refreshHash, request.DeviceInfo, ipAddress, refreshExp, ct).ConfigureAwait(false);

            userData.AccessToken = accessToken;
            userData.AccessTokenExpiresAtUtc = accessExp;
            userData.RefreshToken = refreshToken;
            userData.RefreshTokenExpiresAtUtc = refreshExp;
            return userData;
        }

        public async Task<LoginResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, string? ipAddress, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);

            byte[] oldHash = HrmSecurityHelper.HashRefreshToken(request.RefreshToken);
            var session = await _repo.FindActiveSessionByTokenHashAsync(oldHash, ct).ConfigureAwait(false);
            if (session is null)
                throw new HrmBusinessException("Refresh Token không hợp lệ hoặc đã hết hạn.", 401, "INVALID_REFRESH_TOKEN");

            // Thu hồi token cũ (rotation) và phát hành cặp Access/Refresh mới.
            await _repo.RevokeSessionAsync(oldHash, "Rotated", ct).ConfigureAwait(false);

            List<UserEffectiveRoleDto> roles = await _repo.GetUserEffectiveSqlRolesAsync(session.Value.UserId, ct).ConfigureAwait(false);
            List<string> permissions = await _repo.GetUserEffectivePermissionsAsync(session.Value.UserId, ct).ConfigureAwait(false);

            (string accessToken, DateTime accessExp) = _jwt.GenerateAccessToken(
                session.Value.UserId, session.Value.Username, session.Value.EmployeeId, roles.Select(r => r.RoleCode));
            (string newRefresh, byte[] newRefreshHash) = HrmSecurityHelper.GenerateRefreshToken();
            DateTime refreshExp = DateTime.UtcNow.AddDays(Math.Max(1, _jwtOptions.RefreshTokenDays));

            await _repo.SaveRefreshSessionAsync(session.Value.UserId, newRefreshHash, "TokenRefresh", ipAddress, refreshExp, ct).ConfigureAwait(false);

            return new LoginResponseDto
            {
                UserId = session.Value.UserId,
                Username = session.Value.Username,
                EmployeeId = session.Value.EmployeeId,
                AccessToken = accessToken,
                AccessTokenExpiresAtUtc = accessExp,
                RefreshToken = newRefresh,
                RefreshTokenExpiresAtUtc = refreshExp,
                Roles = roles,
                Permissions = permissions
            };
        }

        public async Task LogoutAsync(RefreshTokenRequestDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            byte[] hash = HrmSecurityHelper.HashRefreshToken(request.RefreshToken);
            await _repo.RevokeSessionAsync(hash, "UserLogout", ct).ConfigureAwait(false);
        }

        public Task<UserPermissionCheckDto> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default)
            => _repo.CheckPermissionAsync(userId, permissionCode, departmentScopeId, ct);

        public async Task<(List<UserEffectiveRoleDto> Roles, List<string> Permissions)> GetMyRolesAndPermissionsAsync(Guid userId, CancellationToken ct = default)
        {
            List<UserEffectiveRoleDto> roles = await _repo.GetUserEffectiveSqlRolesAsync(userId, ct).ConfigureAwait(false);
            List<string> perms = await _repo.GetUserEffectivePermissionsAsync(userId, ct).ConfigureAwait(false);
            return (roles, perms);
        }

        public async Task<Guid> CreateUserAsync(CreateUserRequestDto request, string? createdBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            (byte[] hash, byte[] salt, int iterations) = HrmSecurityHelper.HashPassword(request.Password);
            return await _repo.CreateUserAsync(request, hash, salt, iterations, createdBy, ct).ConfigureAwait(false);
        }

        public async Task SyncUserToSqlRoleAsync(UserRoleSyncDto request, Guid? actorUserId, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            await _repo.SyncUserToSqlRoleAsync(request.UserId, request.RoleId, request.Action, actorUserId, ct).ConfigureAwait(false);
        }
    }
}
