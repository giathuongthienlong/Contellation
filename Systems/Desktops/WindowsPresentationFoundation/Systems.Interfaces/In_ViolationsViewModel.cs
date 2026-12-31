// Thêm mới: Giao diện ViewModel màn hình 05.1 Vi phạm & Kỷ luật (Biên bản, Chứng cứ, Khiếu nại, Loại vi phạm).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 05.1 Vi phạm &amp; Kỷ luật.</summary>
    public interface In_ViolationsViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        bool CanDelete { get; }
        bool CanApprove { get; }
        string ActiveCompanyId { get; }

        int TotalViolations { get; }
        int PendingViolations { get; }
        int OpenAppeals { get; }
        decimal TotalPenaltyAmount { get; }

        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_ViolationType> ViolationTypes { get; }
        ObservableCollection<En_EmployeeViolation> Violations { get; }
        ObservableCollection<En_EmployeeViolationAppeal> Appeals { get; }
        ObservableCollection<En_EmployeeViolationEvidence> SelectedEvidences { get; }

        // Dialog lập biên bản vi phạm
        En_EmployeeProfile? NewViolationEmployee { get; set; }
        En_ViolationType? NewViolationType { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewViolationDateText kiểu string bằng NewViolationDate kiểu DateTime?.
        DateTime? NewViolationDate { get; set; }
        string NewViolationPenaltyText { get; set; }
        string NewViolationKpiText { get; set; }
        string NewViolationDesc { get; set; }

        // Dialog chứng cứ vi phạm
        En_EmployeeViolation? SelectedViolation { get; set; }
        bool IsSelectedViolationWritable { get; }
        string NewEvidenceFileName { get; set; }
        string NewEvidenceFileUrl { get; set; }
        string NewEvidenceDesc { get; set; }

        // Dialog nộp & xử lý khiếu nại
        En_EmployeeViolationAppeal? SelectedAppeal { get; set; }
        string NewAppealReason { get; set; }
        string ResolveDecision { get; set; }
        string ResolveNote { get; set; }
        string ResolvePenaltyText { get; set; }
        ObservableCollection<string> ResolveDecisionOptions { get; }

        // Dialog tạo loại vi phạm
        string NewTypeCode { get; set; }
        string NewTypeName { get; set; }
        string NewTypeSeverityText { get; set; }
        string NewTypePenaltyText { get; set; }
        string NewTypeKpiText { get; set; }

        ICommand RefreshCommand { get; }
        ICommand OpenCreateViolationDialogCommand { get; }
        ICommand CreateViolationCommand { get; }
        ICommand ApproveViolationCommand { get; }
        ICommand RejectViolationCommand { get; }
        ICommand DeleteViolationCommand { get; }
        ICommand OpenEvidenceDialogCommand { get; }
        ICommand AddEvidenceCommand { get; }
        ICommand OpenAppealDialogCommand { get; }
        ICommand SubmitAppealCommand { get; }
        ICommand StartAppealReviewCommand { get; }
        ICommand OpenResolveAppealDialogCommand { get; }
        ICommand ResolveAppealCommand { get; }
        ICommand OpenCreateTypeDialogCommand { get; }
        ICommand CreateTypeCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
