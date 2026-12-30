// Thêm mới: Giao diện nút cây sơ đồ tổ chức đa công ty (Công ty -> Phòng ban -> Nhân sự) cho màn hình 02.4.
using System.Collections.ObjectModel;

namespace Systems.Interfaces
{
    /// <summary>
    /// Nút hiển thị trong cây đa công ty và cơ cấu phòng ban trên màn hình 02.4.
    /// </summary>
    public interface In_OrgTreeNode
    {
        string NodeId { get; }
        string NodeType { get; }
        string Title { get; }
        string Subtitle { get; }
        string CompanyId { get; }
        string? DepartmentId { get; }
        int EmployeeCount { get; }
        bool IsExpanded { get; set; }
        bool IsSelected { get; set; }
        ObservableCollection<In_OrgTreeNode> Children { get; }
    }
}
