// Thêm mới: Interface phiếu đánh giá định kỳ của nhân sự.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_PerformanceReview : In_TenantEntity<int>
    {
        string IdCycle { get; set; }
        string IdEmployee { get; set; }
        string? ReviewerId { get; set; }
        decimal? SelfScore { get; set; }
        decimal? ManagerScore { get; set; }
        decimal? FinalScore { get; set; }
        string? Summary { get; set; }
        string Status { get; set; }
    }
}
