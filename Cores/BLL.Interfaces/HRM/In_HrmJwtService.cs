// Thay đổi: Bổ sung overload phát hành JWT mang kèm thông tin đa công ty (ActiveCompanyId, AllowedCompanyIds) và danh sách Module được phép.
using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_HrmJwtService
    {
        (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(Guid userId, string username, string? employeeId, IEnumerable<string> roles);
        (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(
            Guid userId,
            string username,
            string? employeeId,
            IEnumerable<string> roles,
            string activeCompanyId,
            IEnumerable<string> allowedCompanyIds,
            IEnumerable<string> allowedModules);
        HrmJwtPrincipal? ValidateAccessToken(string token);
    }
}
