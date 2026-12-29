// Thêm mới: Interface tạo tài khoản người dùng mới.
namespace DTO.Interfaces.Authentication
{
    public interface In_CreateUserRequest
    {
        string Username { get; set; }
        string? Email { get; set; }
        string Password { get; set; }
        string? EmployeeId { get; set; }
        string RoleId { get; set; }
        string? DepartmentScopeId { get; set; }
        string? CompanyId { get; set; }
        string AccessScope { get; set; }
            string? SqlLoginName { get; set; }
        string? SqlDatabaseUserName { get; set; }
    }
}
