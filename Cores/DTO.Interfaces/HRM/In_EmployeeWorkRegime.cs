// Thêm mới: Interface gán chế độ công cho nhân viên theo khoảng thời gian hiệu lực (A4).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeWorkRegime : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string WorkRegimeId { get; set; }
        DateTime EffectiveFrom { get; set; }
        DateTime? EffectiveTo { get; set; }
        string? Note { get; set; }
    }
}
