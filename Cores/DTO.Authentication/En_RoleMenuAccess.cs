// Thêm mới: Thực thể phân quyền Menu cho Vai trò ánh xạ bảng [RoleMenuAccess] (A7).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    [SqlTable("RoleMenuAccess", Schema = "dbo")]
    public sealed class En_RoleMenuAccess : En_AuditableEntity<int>, In_RoleMenuAccess
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string RoleId { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string MenuId { get; set; } = string.Empty;

        [StringLength(50)]
        public string? CompanyId { get; set; }

        public bool CanView { get; set; } = true;
        public bool CanCreate { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanDelete { get; set; }
        public bool CanApprove { get; set; }
    }
}
