// Thay đổi: Triển khai In_JwtPrincipal và bổ sung ActiveCompanyId, AllowedCompanyIds, AllowedModules để mọi API tự động lọc đa công ty & phân quyền module.
using DTO.Interfaces.Authentication;

namespace DTO.HRM
{
    public sealed class HrmJwtPrincipal : In_JwtPrincipal
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? EmployeeId { get; set; }
        public string ActiveCompanyId { get; set; } = "CMP_A";
        public List<string> AllowedCompanyIds { get; set; } = new();
        public List<string> AllowedModules { get; set; } = new();
        public List<string> Roles { get; set; } = new();
        public List<string> SqlRoles { get; set; } = new();
        public DateTime ExpiresAtUtc { get; set; }
    }
}
