// Thêm mới: Interface nút cây Menu hiệu lực trả về cho WPF client sau khi lọc theo Module và Vai trò (A7).
namespace DTO.Interfaces.Authentication
{
    public interface In_UserMenuTreeNode
    {
        string Id { get; set; }
        string ModuleId { get; set; }
        string ModuleCode { get; set; }
        string? ParentMenuId { get; set; }
        string MenuCode { get; set; }
        string DisplayName { get; set; }
        string? RoutePath { get; set; }
        string? IconKey { get; set; }
        int SortOrder { get; set; }
        bool CanView { get; set; }
        bool CanCreate { get; set; }
        bool CanUpdate { get; set; }
        bool CanDelete { get; set; }
        bool CanApprove { get; set; }
        List<In_UserMenuTreeNode> Children { get; set; }
    }
}
