// Thêm mới: Interface giải quyết khiếu nại vi phạm (duyệt/từ chối và điều chỉnh phạt/KPI) (A1).
namespace DTO.Interfaces.HRM
{
    public interface In_ResolveAppealRequest
    {
        bool Approve { get; set; }
        string? ResolutionNote { get; set; }
        decimal? AdjustedPenaltyAmount { get; set; }
        decimal? AdjustedKpiPoints { get; set; }
    }
}
