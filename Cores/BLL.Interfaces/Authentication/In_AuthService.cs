// Thay đổi: Bổ sung các hàm đa công ty (GetAccessibleCompaniesAsync, SwitchCompanyAsync) và phân quyền module (GetAllowedModulesAsync), chấp nhận cả In_ interface.
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace BLL.Interfaces
{
    public interface In_AuthService
    {
        Task<In_LoginResponse> LoginAsync(In_Login request, string? ipAddress, string? userAgent, CancellationToken ct = default);
        Task<In_LoginResponse> RefreshTokenAsync(In_RefreshTokenRequest request, string? ipAddress, CancellationToken ct = default);
        Task LogoutAsync(In_RefreshTokenRequest request, CancellationToken ct = default);
        // Thêm mới: Cấp JWT + RefreshToken cho phiên đăng nhập bằng mã QR đã được ứng dụng Mobile xác nhận.
        Task<In_LoginResponse> IssueLoginForApprovedQrAsync(Guid userId, string username, string? employeeId, string? preferredCompanyId, string? ipAddress, CancellationToken ct = default);
        Task<In_LoginResponse> SwitchCompanyAsync(HrmJwtPrincipal principal, In_SwitchCompanyRequest request, string? ipAddress, CancellationToken ct = default);
        Task<List<En_Company>> GetAccessibleCompaniesAsync(Guid userId, CancellationToken ct = default);
        Task<List<En_AppModule>> GetAllowedModulesAsync(Guid userId, string? companyId = null, CancellationToken ct = default);
        Task<In_UserPermissionCheck> CheckPermissionAsync(Guid userId, string permissionCode, string? departmentScopeId = null, CancellationToken ct = default);
        Task<(List<In_UserEffectiveRole> Roles, List<string> Permissions)> GetMyRolesAndPermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<Guid> CreateUserAsync(In_CreateUserRequest request, string? createdBy, CancellationToken ct = default);
        Task SyncUserToSqlRoleAsync(In_UserRoleSync request, Guid? actorUserId, CancellationToken ct = default);
    }
}
