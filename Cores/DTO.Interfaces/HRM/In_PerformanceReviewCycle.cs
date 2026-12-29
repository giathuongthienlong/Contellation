// Thêm mới: Interface kỳ đánh giá năng lực định kỳ.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_PerformanceReviewCycle : In_TenantEntity<string>
    {
        string CycleName { get; set; }
        DateTime StartDate { get; set; }
        DateTime EndDate { get; set; }
        string Status { get; set; }
    }
}
