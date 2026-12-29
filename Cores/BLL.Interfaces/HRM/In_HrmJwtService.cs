using DTO.HRM;

namespace BLL.Interfaces
{
    /// <summary>
    /// Dịch vụ phát hành và xác thực JWT chuẩn HS256 thuần .NET BCL (0 thư viện ngoài).
    /// </summary>
    public interface In_HrmJwtService
    {
        (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(Guid userId, string username, string? employeeId, IEnumerable<string> roles);
        HrmJwtPrincipal? ValidateAccessToken(string token);
    }
}
