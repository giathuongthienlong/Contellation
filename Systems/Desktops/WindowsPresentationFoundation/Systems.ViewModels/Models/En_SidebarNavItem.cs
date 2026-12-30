// Thêm mới: Thực thể mục điều hướng trên thanh bên trái của Main Shell 01.2.
using Contellation.General;
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Mục menu điều hướng trên thanh bên trái, thông báo thay đổi IsSelected cho giao diện WPF.
    /// </summary>
    public sealed class En_SidebarNavItem : OnChanged, In_SidebarNavItem
    {
        private bool _isSelected;

        public string Id { get; set; } = string.Empty;
        public string MenuCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? RoutePath { get; set; }
        public string? IconKey { get; set; }
        // Thêm mới: Biểu tượng mặc định cho mục menu trên thanh điều hướng trái.
        public string IconKind { get; set; } = "fa:CircleCheck";

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public bool CanView { get; set; } = true;
        public bool CanCreate { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanDelete { get; set; }
        public bool CanApprove { get; set; }
    }
}
