using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace DAL.Interfaces
{
    public interface In_UserManagementRepository
    {
        Task<In_UserCredentialRecord?> GetCredentialByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
        Task<(bool Success, string? ErrorCode, string? Message, In_LoginResponse? UserData)> ExecuteLoginAsync(
            string usernameOrEmail, byte[]? passwordHash, string? ipAddress, string? userAgent, CancellationToken ct = default);
        Task<In_UserPermissionCheck> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default);
        Task SyncUserToSqlRoleAsync(Guid userId, string roleId, string action, Guid? actorUserId, CancellationToken ct = default);
        Task<List<In_UserEffectiveRole>> GetUserEffectiveSqlRolesAsync(Guid userId, CancellationToken ct = default);
        Task<List<string>> GetUserEffectivePermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<Guid> CreateUserAsync(En_CreateUserRequest request, byte[] passwordHash, byte[] passwordSalt, int iterations, string? createdBy, CancellationToken ct = default);
        Task SaveRefreshSessionAsync(Guid userId, byte[] refreshTokenHash, string? deviceInfo, string? ipAddress, DateTime expiresAtUtc, CancellationToken ct = default);
        Task<(Guid SessionId, Guid UserId, string Username, string? EmployeeId)?> FindActiveSessionByTokenHashAsync(byte[] refreshTokenHash, CancellationToken ct = default);
        Task RevokeSessionAsync(byte[] refreshTokenHash, string reason, CancellationToken ct = default);
    }
}
