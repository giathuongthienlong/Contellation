// Thêm mới: Interface danh mục API Endpoint theo phân hệ (A7).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.Authentication
{
    public interface In_AppApiEndpoint : In_AuditableEntity<string>
    {
        string ModuleId { get; set; }
        string HttpMethod { get; set; }
        string RouteTemplate { get; set; }
        string DisplayName { get; set; }
        string? RequiredPermissionCode { get; set; }
        bool IsActive { get; set; }
    }
}
