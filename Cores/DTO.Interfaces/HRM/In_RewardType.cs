// Thêm mới: Interface danh mục loại khen thưởng.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_RewardType : In_TenantEntity<string>
    {
        string Code { get; set; }
        string DisplayName { get; set; }
        decimal DefaultBonusAmount { get; set; }
        decimal DefaultKpiBonusPoints { get; set; }
    }
}
