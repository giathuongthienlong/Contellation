// Thêm mới: Giao diện ViewModel màn hình 05.2 Khen thưởng.
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 05.2 Khen thưởng.</summary>
    public interface In_RewardsViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        bool CanApprove { get; }
        string ActiveCompanyId { get; }

        int TotalRewards { get; }
        int ApprovedRewards { get; }
        decimal TotalBonusAmount { get; }

        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_RewardType> RewardTypes { get; }
        ObservableCollection<En_EmployeeReward> Rewards { get; }

        En_EmployeeProfile? NewRewardEmployee { get; set; }
        En_RewardType? NewRewardType { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewRewardDateText kiểu string bằng NewRewardDate kiểu DateTime?.
        DateTime? NewRewardDate { get; set; }
        string NewRewardBonusText { get; set; }
        string NewRewardKpiText { get; set; }
        string NewRewardReason { get; set; }

        string NewTypeCode { get; set; }
        string NewTypeName { get; set; }
        string NewTypeBonusText { get; set; }
        string NewTypeKpiText { get; set; }

        ICommand RefreshCommand { get; }
        ICommand OpenCreateRewardDialogCommand { get; }
        ICommand CreateRewardCommand { get; }
        ICommand ApproveRewardCommand { get; }
        ICommand RejectRewardCommand { get; }
        ICommand OpenCreateTypeDialogCommand { get; }
        ICommand CreateTypeCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
