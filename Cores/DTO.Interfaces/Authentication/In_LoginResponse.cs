// Thay đổi: Bổ sung ActiveCompanyId, AccessibleCompanies và AllowedModules để trả đầy đủ phạm vi đa công ty & phân hệ khi đăng nhập.
using DTO.Authentication;
using DTO.HRM;

namespace DTO.Interfaces.Authentication
{
    public interface In_LoginResponse
    {
        Guid UserId { get; set; }
        string Username { get; set; }
        string? Email { get; set; }
        string? EmployeeId { get; set; }
        bool MustChangePassword { get; set; }
        string AccessToken { get; set; }
        DateTime AccessTokenExpiresAtUtc { get; set; }
        string RefreshToken { get; set; }
        DateTime RefreshTokenExpiresAtUtc { get; set; }
        string ActiveCompanyId { get; set; }
        List<En_Company> AccessibleCompanies { get; set; }
        List<string> AllowedModules { get; set; }
        List<UserEffectiveRoleDto> Roles { get; set; }
        List<string> Permissions { get; set; }
    }
}
