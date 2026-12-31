// Thêm mới: Giao diện ViewModel màn hình 04.3 Đánh giá KPI nhân sự theo kỳ.
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 04.3 Đánh giá KPI.</summary>
    public interface In_KpiEvaluationViewModel
    {
        bool IsLoading { get; }
        bool CanApprove { get; }
        string ActiveCompanyId { get; }

        ObservableCollection<En_PayrollPeriod> Periods { get; }
        En_PayrollPeriod? SelectedPeriod { get; set; }
        ObservableCollection<En_EmployeeKpiDetail> KpiRows { get; }
        En_EmployeeKpiDetail? SelectedKpi { get; set; }

        decimal AverageScore10 { get; }
        int GradeACount { get; }
        decimal TotalKpiBonus { get; }
        int TotalEvaluated { get; }

        ICommand RefreshCommand { get; }
        ICommand CalculateKpiCommand { get; }
        ICommand OpenDetailDialogCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
