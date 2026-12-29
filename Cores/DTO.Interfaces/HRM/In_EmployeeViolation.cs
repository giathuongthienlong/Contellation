// Thêm mới: Interface ghi nhận vi phạm & kỷ luật nhân sự (ảnh hưởng trừ lương và trừ điểm KPI khi được duyệt).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeViolation : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string IdViolationType { get; set; }
        DateTime ViolationDate { get; set; }
        string? Description { get; set; }
        string? EvidenceUrl { get; set; }
        decimal PenaltyAmount { get; set; }
        decimal KpiPenaltyPoints { get; set; }
        string ApprovalStatus { get; set; }
        string? ApprovedBy { get; set; }
        DateTime? ApprovedAt { get; set; }
    }
}
