// Thay đổi: Bổ sung phạm vi đa công ty và danh sách Module (HRM/CRM...) được phép truy cập vào phản hồi đăng nhập.
using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_LoginResponse : In_LoginResponse
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? EmployeeId { get; set; }
        public bool MustChangePassword { get; set; }
        public string AccessToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAtUtc { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
        public string ActiveCompanyId { get; set; } = "CMP_A";
        public List<En_Company> AccessibleCompanies { get; set; } = new();
        public List<string> AllowedModules { get; set; } = new();
        public List<In_UserEffectiveRole> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }
}
