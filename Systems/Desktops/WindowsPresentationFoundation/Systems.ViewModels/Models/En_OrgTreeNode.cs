// Thêm mới: Thực thể nút cây sơ đồ tổ chức đa công ty cho màn hình 02.4.
using Contellation.General;
using System.Collections.ObjectModel;
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Nút dữ liệu hiển thị Công ty / Phòng ban trên cây sơ đồ tổ chức 02.4.
    /// </summary>
    public sealed class En_OrgTreeNode : OnChanged, In_OrgTreeNode
    {
        private bool _isExpanded = true;
        private bool _isSelected;

        public string NodeId { get; set; } = string.Empty;
        public string NodeType { get; set; } = "Company";
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string? DepartmentId { get; set; }
        public int EmployeeCount { get; set; }
        public bool IsExpanded { get => _isExpanded; set => SetProperty(ref _isExpanded, value); }
        public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
        public ObservableCollection<In_OrgTreeNode> Children { get; } = new();
    }
}
