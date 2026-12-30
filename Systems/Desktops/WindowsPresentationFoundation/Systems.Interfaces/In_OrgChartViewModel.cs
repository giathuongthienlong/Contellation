// Thêm mới: Giao diện ViewModel màn hình 02.4 Sơ đồ tổ chức & Cây đa công ty (A, AB, AC, phòng ban, chức vụ).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 02.4 Sơ đồ tổ chức và cây đa công ty.
    /// </summary>
    public interface In_OrgChartViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        int TotalCompanies { get; }
        int TotalDepartments { get; }
        int TotalPositions { get; }
        int TotalEmployees { get; }
        ObservableCollection<In_OrgTreeNode> TreeRoots { get; }
        In_OrgTreeNode? SelectedNode { get; set; }
        ObservableCollection<En_CompanyPosition> Positions { get; }
        ObservableCollection<En_EmployeeProfile> NodeEmployees { get; }
        bool CanSwitchToSelectedCompany { get; }

        ICommand RefreshCommand { get; }
        ICommand SelectNodeCommand { get; }
        ICommand SwitchToSelectedCompanyCommand { get; }
        ICommand OpenEmployeeDetailCommand { get; }

        Task LoadAsync(CancellationToken ct = default);
    }
}
