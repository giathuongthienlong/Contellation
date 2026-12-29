// Thêm mới: Thực thể vai trò hiệu lực của người dùng trong SQL Server (tách từ AuthDtos.cs sang chuẩn En_/In_).
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_UserEffectiveRole : In_UserEffectiveRole
    {
        public string RoleId { get; set; } = string.Empty;
        public string RoleCode { get; set; } = string.Empty;
        public string RoleDisplayName { get; set; } = string.Empty;
        public byte ManagementLevel { get; set; }
        public string ScopeType { get; set; } = "Self";
        public string? DepartmentScopeId { get; set; }
        public string SqlRoleName { get; set; } = string.Empty;
        public bool IsMemberInSqlServer { get; set; }
    }
}
