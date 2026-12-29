// Thêm mới: Interface thông tin vai trò người dùng ánh xạ với SQL Server Database Role từ [vw_UserEffectiveSqlRoles] (tách từ AuthDtos.cs).
namespace DTO.Interfaces.Authentication
{
    public interface In_UserEffectiveRole
    {
        string RoleId { get; set; }
        string RoleCode { get; set; }
        string RoleDisplayName { get; set; }
        byte ManagementLevel { get; set; }
        string ScopeType { get; set; }
        string? DepartmentScopeId { get; set; }
        string SqlRoleName { get; set; }
        bool IsMemberInSqlServer { get; set; }
    }
}
