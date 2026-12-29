// Thêm mới: Interface yêu cầu đồng bộ vai trò ứng dụng sang SQL Server Database Role.
namespace DTO.Interfaces.Authentication
{
    public interface In_UserRoleSync
    {
        Guid UserId { get; set; }
        string RoleId { get; set; }
        string Action { get; set; }
    }
}
