// Thêm mới: Interface danh mục loại vi phạm (kế thừa In_TenantEntity cho đa công ty).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_ViolationType : In_TenantEntity<string>
    {
        string Code { get; set; }
        string DisplayName { get; set; }
        int SeverityLevel { get; set; }
        decimal DefaultPenaltyAmount { get; set; }
        decimal DefaultKpiPenaltyPoints { get; set; }
    }
}
