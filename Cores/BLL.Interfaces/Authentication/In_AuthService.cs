using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace BLL.Interfaces
{
    public interface In_AuthService
    {
        Task<In_LoginResponse> LoginAsync(In_Login request, string? ipAddress, string? userAgent, CancellationToken ct = default);
        Task<In_LoginResponse> RefreshTokenAsync(RefreshTokenRequestDto request, string? ipAddress, CancellationToken ct = default);
        Task LogoutAsync(RefreshTokenRequestDto request, CancellationToken ct = default);
        Task<UserPermissionCheckDto> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default);
        Task<(List<UserEffectiveRoleDto> Roles, List<string> Permissions)> GetMyRolesAndPermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<Guid> CreateUserAsync(CreateUserRequestDto request, string? createdBy, CancellationToken ct = default);
        Task SyncUserToSqlRoleAsync(UserRoleSyncDto request, Guid? actorUserId, CancellationToken ct = default);
    }
}
