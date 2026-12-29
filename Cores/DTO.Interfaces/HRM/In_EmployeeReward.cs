// Thêm mới: Interface khen thưởng nhân sự (cộng thưởng lương & điểm KPI khi được duyệt).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeReward : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string IdRewardType { get; set; }
        DateTime RewardDate { get; set; }
        string? Reason { get; set; }
        decimal BonusAmount { get; set; }
        decimal KpiBonusPoints { get; set; }
        string ApprovalStatus { get; set; }
        string? ApprovedBy { get; set; }
        DateTime? ApprovedAt { get; set; }
    }
}
