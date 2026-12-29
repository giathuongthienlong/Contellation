using DTO.HRM;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public class En_LoginResponse : In_LoginResponse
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
        public List<UserEffectiveRoleDto> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }
}
