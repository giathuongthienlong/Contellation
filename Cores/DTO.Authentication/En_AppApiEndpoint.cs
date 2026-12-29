// Thêm mới: Thực thể danh mục API Endpoint theo phân hệ ánh xạ bảng [AppApiEndpoint] (A7).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    [SqlTable("AppApiEndpoint", Schema = "dbo")]
    public sealed class En_AppApiEndpoint : En_AuditableEntity<string>, In_AppApiEndpoint
    {
        [SqlKey]
        [Required]
        [StringLength(50)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string ModuleId { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string HttpMethod { get; set; } = "GET";

        [Required]
        [StringLength(200)]
        public string RouteTemplate { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? RequiredPermissionCode { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
