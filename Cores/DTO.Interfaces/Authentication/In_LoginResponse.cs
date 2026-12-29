using DTO.HRM;

namespace DTO.Interfaces.Authentication
{
    public interface In_LoginResponse
    {
        public Guid UserId { get; set; }
        public string Username { get; set; }
        public string? Email { get; set; }
        public string? EmployeeId { get; set; }
        public bool MustChangePassword { get; set; }
        public string AccessToken { get; set; }
        public DateTime AccessTokenExpiresAtUtc { get; set; }
        public string RefreshToken { get; set; }
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
        public List<UserEffectiveRoleDto> Roles { get; set; }
        public List<string> Permissions { get; set; }
    }
}
