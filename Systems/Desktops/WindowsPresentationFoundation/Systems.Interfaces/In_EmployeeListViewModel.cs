// Thêm mới: Giao diện ViewModel màn hình 02.1 Danh sách nhân sự (tìm kiếm, lọc, phân trang, xuất CSV, điều hướng chi tiết).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 02.1 Danh sách nhân sự.
    /// </summary>
    public interface In_EmployeeListViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        string SearchKeyword { get; set; }
        string? SelectedDepartmentId { get; set; }
        string SelectedStatusFilter { get; set; }
        int CurrentPage { get; }
        int TotalPages { get; }
        int TotalCount { get; }
        string PagingSummary { get; }
        bool CanCreate { get; }
        bool CanUpdate { get; }
        bool CanDelete { get; }
        // Thêm mới: Mã công ty đang làm việc để ẩn nút Xóa và gắn nhãn chỉ xem cho nhân sự thuộc công ty con.
        string ActiveCompanyId { get; }
        ObservableCollection<En_Department> Departments { get; }
        ObservableCollection<string> StatusFilterOptions { get; }
        ObservableCollection<En_EmployeeProfile> PagedEmployees { get; }
        En_EmployeeProfile? SelectedEmployee { get; set; }

        ICommand RefreshCommand { get; }
        ICommand SearchCommand { get; }
        ICommand AddEmployeeCommand { get; }
        ICommand OpenDetailCommand { get; }
        ICommand OpenResumeCommand { get; }
        ICommand DeleteEmployeeCommand { get; }
        ICommand ExportCsvCommand { get; }
        ICommand PrevPageCommand { get; }
        ICommand NextPageCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
