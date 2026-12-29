// Thêm mới: Thực thể nút cây Menu hiệu lực cho người dùng (WPF client) (A7).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_UserMenuTreeNode : In_UserMenuTreeNode
    {
        public string Id { get; set; } = string.Empty;
        public string ModuleId { get; set; } = string.Empty;
        public string ModuleCode { get; set; } = string.Empty;
        public string? ParentMenuId { get; set; }
        public string MenuCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? RoutePath { get; set; }
        public string? IconKey { get; set; }
        public int SortOrder { get; set; }
        public bool CanView { get; set; }
        public bool CanCreate { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanDelete { get; set; }
        public bool CanApprove { get; set; }
        [SqlIgnore]
        public List<In_UserMenuTreeNode> Children { get; set; } = new();
    }
}
