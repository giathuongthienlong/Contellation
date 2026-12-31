// Thêm mới: Giao diện ViewModel màn hình 04.2 Tính lương chuẩn VN (BHXH/BHYT/BHTN, thuế TNCN 7 bậc, phiếu lương).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 04.2 Tính lương chuẩn VN.</summary>
    public interface In_PayrollVnViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        bool CanApprove { get; }
        string ActiveCompanyId { get; }

        ObservableCollection<En_PayrollPeriod> Periods { get; }
        En_PayrollPeriod? SelectedPeriod { get; set; }
        ObservableCollection<En_PayrollSummary> Summaries { get; }
        En_PayrollSummary? SelectedPayslip { get; set; }

        decimal TotalGross { get; }
        decimal TotalInsurance { get; }
        decimal TotalPit { get; }
        decimal TotalNet { get; }

        // Form tạo kỳ lương mới (Dialog)
        string NewPeriodId { get; set; }
        // Sửa: Thay năm, tháng dạng chuỗi bằng khoảng ngày của kỳ lương để liên kết DatePicker.
        /// <summary>Ngày bắt đầu của kỳ lương mới.</summary>
        DateTime? NewFromDate { get; set; }
        /// <summary>Ngày kết thúc của kỳ lương mới.</summary>
        DateTime? NewToDate { get; set; }
        string NewStandardDaysText { get; set; }

        ICommand RefreshCommand { get; }
        ICommand CalculatePayrollCommand { get; }
        ICommand OpenCreatePeriodDialogCommand { get; }
        ICommand CreatePeriodCommand { get; }
        ICommand OpenPayslipDialogCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
