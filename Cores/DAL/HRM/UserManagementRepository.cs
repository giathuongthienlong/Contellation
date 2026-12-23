// Thêm mới: Repository tầng DAL thao tác với CSDL [UserManagement] (sp_LoginUser, sp_CheckUserPermission, sp_SyncUserToSqlRole, UserSessions).
using System.Data;
using DTO.HRM;

namespace DAL.HRM
{
    public interface In_UserManagementRepository
    {
        Task<UserCredentialRecordDto?> GetCredentialByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
        Task<(bool Success, string? ErrorCode, string? Message, LoginResponseDto? UserData)> ExecuteLoginAsync(
            string usernameOrEmail, byte[]? passwordHash, string? ipAddress, string? userAgent, CancellationToken ct = default);
        Task<UserPermissionCheckDto> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default);
        Task SyncUserToSqlRoleAsync(Guid userId, string roleId, string action, Guid? actorUserId, CancellationToken ct = default);
        Task<List<UserEffectiveRoleDto>> GetUserEffectiveSqlRolesAsync(Guid userId, CancellationToken ct = default);
        Task<List<string>> GetUserEffectivePermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<Guid> CreateUserAsync(CreateUserRequestDto request, byte[] passwordHash, byte[] passwordSalt, int iterations, string? createdBy, CancellationToken ct = default);
        Task SaveRefreshSessionAsync(Guid userId, byte[] refreshTokenHash, string? deviceInfo, string? ipAddress, DateTime expiresAtUtc, CancellationToken ct = default);
        Task<(Guid SessionId, Guid UserId, string Username, string? EmployeeId)?> FindActiveSessionByTokenHashAsync(byte[] refreshTokenHash, CancellationToken ct = default);
        Task RevokeSessionAsync(byte[] refreshTokenHash, string reason, CancellationToken ct = default);
    }

    public sealed class UserManagementRepository : In_UserManagementRepository
    {
        private readonly In_HrmDbContext _db;

        public UserManagementRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<UserCredentialRecordDto?> GetCredentialByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default)
        {
            const string sql = @"
SELECT TOP 1 [UserId], [Username], [PasswordHash], [PasswordSalt], [PasswordIterations]
FROM [dbo].[Users]
WHERE ([Username] = @UsernameOrEmail OR [Email] = @UsernameOrEmail) AND [IsDeleted] = 0;";

            DataTable dt = await _db.UserManagementDb.GetDataTableAsync(sql, new { UsernameOrEmail = usernameOrEmail }, ct: ct).ConfigureAwait(false);
            if (dt.Rows.Count == 0) return null;

            DataRow r = dt.Rows[0];
            return new UserCredentialRecordDto
            {
                UserId = HrmDataMapper.GetGuid(r, "UserId"),
                Username = HrmDataMapper.GetString(r, "Username"),
                PasswordHash = HrmDataMapper.GetBytes(r, "PasswordHash"),
                PasswordSalt = HrmDataMapper.GetBytes(r, "PasswordSalt"),
                PasswordIterations = HrmDataMapper.GetInt(r, "PasswordIterations")
            };
        }

        public async Task<(bool Success, string? ErrorCode, string? Message, LoginResponseDto? UserData)> ExecuteLoginAsync(
            string usernameOrEmail, byte[]? passwordHash, string? ipAddress, string? userAgent, CancellationToken ct = default)
        {
            const string sql = "EXEC [dbo].[sp_LoginUser] @UsernameOrEmail = @UsernameOrEmail, @PasswordHash = @PasswordHash, @IpAddress = @IpAddress, @UserAgent = @UserAgent;";
            DataSet ds = await _db.UserManagementDb.GetDataSetTableAsync(
                sql,
                new { UsernameOrEmail = usernameOrEmail, PasswordHash = passwordHash, IpAddress = ipAddress, UserAgent = userAgent },
                ct).ConfigureAwait(false);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return (false, "LOGIN_ERROR", "Không nhận được phản hồi từ sp_LoginUser.", null);

            DataRow r0 = ds.Tables[0].Rows[0];
            bool ok = HrmDataMapper.GetBool(r0, "Success");
            if (!ok)
            {
                return (false, HrmDataMapper.GetNullableString(r0, "ErrorCode"), HrmDataMapper.GetNullableString(r0, "Message"), null);
            }

            LoginResponseDto result = new()
            {
                UserId = HrmDataMapper.GetGuid(r0, "UserId"),
                Username = HrmDataMapper.GetString(r0, "Username"),
                Email = HrmDataMapper.GetNullableString(r0, "Email"),
                EmployeeId = HrmDataMapper.GetNullableString(r0, "EmployeeId"),
                MustChangePassword = HrmDataMapper.GetBool(r0, "MustChangePassword")
            };

            if (ds.Tables.Count > 1)
            {
                foreach (DataRow rr in ds.Tables[1].Rows)
                    result.Roles.Add(MapEffectiveRole(rr));
            }

            if (ds.Tables.Count > 2)
            {
                foreach (DataRow rp in ds.Tables[2].Rows)
                    result.Permissions.Add(HrmDataMapper.GetString(rp, "PermissionCode"));
            }

            return (true, null, null, result);
        }

        public async Task<UserPermissionCheckDto> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default)
        {
            const string sql = "EXEC [dbo].[sp_CheckUserPermission] @UserId = @UserId, @PermissionCode = @PermissionCode, @DepartmentScopeId = @DepartmentScopeId;";
            DataTable dt = await _db.UserManagementDb.GetDataTableAsync(
                sql,
                new { UserId = userId, PermissionCode = permissionCode, DepartmentScopeId = departmentScopeId },
                ct).ConfigureAwait(false);

            if (dt.Rows.Count == 0)
                return new UserPermissionCheckDto { IsAllowed = false, DecisionSource = "NO_RESULT", ManagementLevel = 255, ScopeType = "Self" };

            DataRow r = dt.Rows[0];
            return new UserPermissionCheckDto
            {
                IsAllowed = HrmDataMapper.GetBool(r, "IsAllowed"),
                DecisionSource = HrmDataMapper.GetString(r, "DecisionSource"),
                ManagementLevel = HrmDataMapper.GetByte(r, "ManagementLevel"),
                ScopeType = HrmDataMapper.GetString(r, "ScopeType")
            };
        }

        public async Task SyncUserToSqlRoleAsync(Guid userId, string roleId, string action, Guid? actorUserId, CancellationToken ct = default)
        {
            const string sql = "EXEC [dbo].[sp_SyncUserToSqlRole] @UserId = @UserId, @RoleId = @RoleId, @Action = @Action, @ActorUserId = @ActorUserId;";
            await _db.UserManagementDb.ExecuteNonQueryAsync(
                sql,
                new { UserId = userId, RoleId = roleId, Action = action, ActorUserId = actorUserId },
                ct).ConfigureAwait(false);
        }

        public async Task<List<UserEffectiveRoleDto>> GetUserEffectiveSqlRolesAsync(Guid userId, CancellationToken ct = default)
        {
            const string sql = "SELECT * FROM [dbo].[vw_UserEffectiveSqlRoles] WHERE [UserId] = @UserId ORDER BY [ManagementLevel] ASC;";
            DataTable dt = await _db.UserManagementDb.GetDataTableAsync(sql, new { UserId = userId }, ct: ct).ConfigureAwait(false);
            List<UserEffectiveRoleDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) list.Add(MapEffectiveRole(r));
            return list;
        }

        public async Task<List<string>> GetUserEffectivePermissionsAsync(Guid userId, CancellationToken ct = default)
        {
            const string sql = @"
SELECT DISTINCT p.[PermissionCode]
FROM [dbo].[UserRoles] ur
INNER JOIN [dbo].[RolePermissions] rp ON rp.[RoleId] = ur.[RoleId] AND rp.[GrantType] = 'ALLOW'
INNER JOIN [dbo].[Permissions] p ON p.[PermissionId] = rp.[PermissionId] AND p.[IsDeleted] = 0
WHERE ur.[UserId] = @UserId
  AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME())
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[UserPermissionOverrides] upo
      WHERE upo.[UserId] = @UserId AND upo.[PermissionId] = p.[PermissionId]
        AND upo.[GrantType] = 'DENY' AND (upo.[ExpiresAt] IS NULL OR upo.[ExpiresAt] > SYSUTCDATETIME())
  )
ORDER BY p.[PermissionCode];";

            DataTable dt = await _db.UserManagementDb.GetDataTableAsync(sql, new { UserId = userId }, ct: ct).ConfigureAwait(false);
            List<string> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) list.Add(HrmDataMapper.GetString(r, "PermissionCode"));
            return list;
        }

        public async Task<Guid> CreateUserAsync(CreateUserRequestDto request, byte[] passwordHash, byte[] passwordSalt, int iterations, string? createdBy, CancellationToken ct = default)
        {
            Guid userId = Guid.NewGuid();
            await _db.UserManagementDb.ExecuteInTransactionAsync(async tx =>
            {
                const string insertUser = @"
INSERT INTO [dbo].[Users]
    ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordIterations], [SqlLoginName], [SqlDatabaseUserName], [UpdateBy])
VALUES
    (@UserId, @Username, @Email, @EmployeeId, @PasswordHash, @PasswordSalt, @PasswordIterations, @SqlLoginName, @SqlDatabaseUserName, @UpdateBy);";

                await tx.ExecuteNonQueryAsync(insertUser, new
                {
                    UserId = userId,
                    request.Username,
                    request.Email,
                    request.EmployeeId,
                    PasswordHash = passwordHash,
                    PasswordSalt = passwordSalt,
                    PasswordIterations = iterations,
                    request.SqlLoginName,
                    request.SqlDatabaseUserName,
                    UpdateBy = createdBy
                }, ct: ct).ConfigureAwait(false);

                const string insertRole = @"
INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId], [DepartmentScopeId], [AssignedBy])
VALUES (@UserId, @RoleId, @DepartmentScopeId, @AssignedBy);";

                await tx.ExecuteNonQueryAsync(insertRole, new
                {
                    UserId = userId,
                    RoleId = string.IsNullOrWhiteSpace(request.RoleId) ? "ROL_EMP" : request.RoleId,
                    request.DepartmentScopeId,
                    AssignedBy = createdBy
                }, ct: ct).ConfigureAwait(false);
            }, ct: ct).ConfigureAwait(false);

            return userId;
        }

        public async Task SaveRefreshSessionAsync(Guid userId, byte[] refreshTokenHash, string? deviceInfo, string? ipAddress, DateTime expiresAtUtc, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[UserSessions] ([UserId], [RefreshTokenHash], [DeviceInfo], [IpAddress], [ExpiresAt])
VALUES (@UserId, @RefreshTokenHash, @DeviceInfo, @IpAddress, @ExpiresAt);";

            await _db.UserManagementDb.ExecuteNonQueryAsync(sql, new
            {
                UserId = userId,
                RefreshTokenHash = refreshTokenHash,
                DeviceInfo = deviceInfo,
                IpAddress = ipAddress,
                ExpiresAt = expiresAtUtc
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task<(Guid SessionId, Guid UserId, string Username, string? EmployeeId)?> FindActiveSessionByTokenHashAsync(byte[] refreshTokenHash, CancellationToken ct = default)
        {
            const string sql = @"
SELECT TOP 1 s.[SessionId], s.[UserId], u.[Username], u.[EmployeeId]
FROM [dbo].[UserSessions] s
INNER JOIN [dbo].[Users] u ON u.[UserId] = s.[UserId]
WHERE s.[RefreshTokenHash] = @RefreshTokenHash
  AND s.[RevokedAt] IS NULL
  AND s.[ExpiresAt] > SYSUTCDATETIME()
  AND u.[IsActive] = 1 AND u.[IsLocked] = 0 AND u.[IsDeleted] = 0;";

            DataTable dt = await _db.UserManagementDb.GetDataTableAsync(sql, new { RefreshTokenHash = refreshTokenHash }, ct: ct).ConfigureAwait(false);
            if (dt.Rows.Count == 0) return null;

            DataRow r = dt.Rows[0];
            return (HrmDataMapper.GetGuid(r, "SessionId"), HrmDataMapper.GetGuid(r, "UserId"),
                HrmDataMapper.GetString(r, "Username"), HrmDataMapper.GetNullableString(r, "EmployeeId"));
        }

        public async Task RevokeSessionAsync(byte[] refreshTokenHash, string reason, CancellationToken ct = default)
        {
            const string sql = @"
UPDATE [dbo].[UserSessions]
SET [RevokedAt] = SYSUTCDATETIME(), [RevokedReason] = @Reason
WHERE [RefreshTokenHash] = @RefreshTokenHash AND [RevokedAt] IS NULL;";

            await _db.UserManagementDb.ExecuteNonQueryAsync(sql, new { RefreshTokenHash = refreshTokenHash, Reason = reason }, ct: ct).ConfigureAwait(false);
        }

        private static UserEffectiveRoleDto MapEffectiveRole(DataRow r) => new()
        {
            RoleId = HrmDataMapper.GetString(r, "RoleId"),
            RoleCode = HrmDataMapper.GetString(r, "RoleCode"),
            RoleDisplayName = HrmDataMapper.GetString(r, "RoleDisplayName"),
            ManagementLevel = HrmDataMapper.GetByte(r, "ManagementLevel"),
            ScopeType = HrmDataMapper.GetString(r, "ScopeType"),
            DepartmentScopeId = HrmDataMapper.GetNullableString(r, "DepartmentScopeId"),
            SqlRoleName = HrmDataMapper.GetString(r, "SqlRoleName"),
            IsMemberInSqlServer = HrmDataMapper.GetBool(r, "IsMemberInSqlServer")
        };
    }
}
