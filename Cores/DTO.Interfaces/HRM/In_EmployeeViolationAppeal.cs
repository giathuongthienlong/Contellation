// Thêm mới: Interface khiếu nại vi phạm theo quy trình nộp -> xem xét -> giải quyết (A1).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeViolationAppeal : In_TenantEntity<int>
    {
        int ViolationId { get; set; }
        string IdEmployee { get; set; }
        string AppealReason { get; set; }
        string? EvidenceUrl { get; set; }
        string Status { get; set; }
        string? ReviewedBy { get; set; }
        DateTime? ReviewedAt { get; set; }
        string? ResolutionNote { get; set; }
        decimal? AdjustedPenaltyAmount { get; set; }
        decimal? AdjustedKpiPoints { get; set; }
    }
}
