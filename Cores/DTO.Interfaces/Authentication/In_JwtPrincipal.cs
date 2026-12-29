// Thêm mới: Interface thông tin định danh sau khi xác thực JWT (kèm danh sách công ty và module được phép truy cập).
namespace DTO.Interfaces.Authentication
{
    public interface In_JwtPrincipal
    {
        Guid UserId { get; set; }
        string Username { get; set; }
        string? EmployeeId { get; set; }
        string ActiveCompanyId { get; set; }
        List<string> AllowedCompanyIds { get; set; }
        List<string> AllowedModules { get; set; }
        List<string> Roles { get; set; }
        List<string> SqlRoles { get; set; }
        DateTime ExpiresAtUtc { get; set; }
    }
}
