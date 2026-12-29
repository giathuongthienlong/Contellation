// Thêm mới: Interface nút menu dạng cây theo phân hệ (A7).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.Authentication
{
    public interface In_AppMenu : In_AuditableEntity<string>
    {
        string ModuleId { get; set; }
        string? ParentMenuId { get; set; }
        string MenuCode { get; set; }
        string DisplayName { get; set; }
        string? RoutePath { get; set; }
        string? IconKey { get; set; }
        int SortOrder { get; set; }
        bool IsVisible { get; set; }
        bool IsActive { get; set; }
    }
}
