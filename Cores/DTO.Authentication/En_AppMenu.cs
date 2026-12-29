// Thêm mới: Thực thể Menu ứng dụng dạng cây theo phân hệ ánh xạ bảng [AppMenu] (A7).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    [SqlTable("AppMenu", Schema = "dbo", ViewName = "vw_AppMenuTree")]
    public sealed class En_AppMenu : En_AuditableEntity<string>, In_AppMenu
    {
        [SqlKey]
        [Required]
        [StringLength(50)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string ModuleId { get; set; } = string.Empty;

        [StringLength(50)]
        public string? ParentMenuId { get; set; }

        [Required]
        [StringLength(60)]
        public string MenuCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? RoutePath { get; set; }

        [StringLength(80)]
        public string? IconKey { get; set; }

        public int SortOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public bool IsActive { get; set; } = true;
    }
}
