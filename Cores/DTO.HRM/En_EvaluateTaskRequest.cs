// Thêm mới: Thực thể yêu cầu chấm điểm KPI công việc.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_EvaluateTaskRequest : In_EvaluateTaskRequest
    {
        [Range(0, 10, ErrorMessage = "{0} phải nằm trong khoảng 0 đến 10 điểm.")]
        [Display(Name = "Điểm KPI (thang 10)")]
        public decimal Score10 { get; set; }

        [Required]
        [StringLength(12)]
        public string EvaluatedByEmployeeId { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? EvaluationComment { get; set; }
    }
}
