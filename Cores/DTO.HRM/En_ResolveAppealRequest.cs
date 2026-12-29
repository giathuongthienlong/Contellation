// Thêm mới: Thực thể yêu cầu giải quyết khiếu nại vi phạm (A1).
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_ResolveAppealRequest : In_ResolveAppealRequest
    {
        public bool Approve { get; set; }

        [StringLength(1000)]
        public string? ResolutionNote { get; set; }

        [Range(0, double.MaxValue)]
        public decimal? AdjustedPenaltyAmount { get; set; }

        [Range(0, 100)]
        public decimal? AdjustedKpiPoints { get; set; }
    }
}
