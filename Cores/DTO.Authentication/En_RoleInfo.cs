// Thêm mới: Thực thể vai trò RBAC ánh xạ bảng [dbo].[Roles] trong [UserManagement] phục vụ màn hình 06.1 Phân quyền.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    /// <summary>Thực thể danh mục vai trò phân quyền hệ thống.</summary>
    [SqlTable("Roles", Schema = "dbo")]
    public sealed class En_RoleInfo : In_RoleInfo
    {
        [SqlKey]
        [Required]
        [StringLength(20)]
        public string RoleId { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string RoleCode { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        public byte ManagementLevel { get; set; }

        [Required]
        [StringLength(20)]
        public string ScopeType { get; set; } = string.Empty;

        public bool IsSystemRole { get; set; }
    }
}
