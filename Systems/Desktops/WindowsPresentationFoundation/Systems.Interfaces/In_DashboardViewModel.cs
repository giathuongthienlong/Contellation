// Thêm mới: Giao diện ViewModel vùng nội dung 01.2 Tổng quan Quản trị Nhân sự.
using Contellation.Custom.Extensions.Inputs;
using System.Collections.ObjectModel;

namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng dữ liệu và lệnh cho vùng Dashboard 01.2.
    /// </summary>
    public interface In_DashboardViewModel
    {
        bool IsLoading { get; set; }
        string PeriodLabel { get; set; }
        bool HasQuickAlert { get; set; }
        string QuickAlertMessage { get; set; }
        bool HasError { get; set; }
        string ErrorMessage { get; set; }
        bool HasActionNotice { get; set; }
        string ActionNoticeMessage { get; set; }

        string TotalEmployeesTitle { get; set; }
        string TotalEmployeesValue { get; set; }
        string TotalEmployeesSubtext { get; set; }

        string TodayAttendanceValue { get; set; }
        string TodayAttendanceSubtext { get; set; }

        string ActiveTasksValue { get; set; }
        string ActiveTasksSubtext { get; set; }

        string MonthlyViolationsValue { get; set; }
        string MonthlyViolationsSubtext { get; set; }

        ObservableCollection<In_DashboardCompanyStat> CompanyStats { get; }
        ObservableCollection<In_DashboardApprovalItem> QuickApprovals { get; }
        ObservableCollection<In_DashboardPayrollRow> PayrollRows { get; }

        IRelayCommand RefreshCommand { get; }
        IRelayCommand ExportReportCommand { get; }
        IRelayCommand AddEmployeeCommand { get; }

        /// <summary>Nạp dữ liệu Dashboard mới nhất từ Contellation.API.</summary>
        Task LoadAsync(CancellationToken ct = default);
    }
}
