// Thêm mới: Thực thể yêu cầu chuyển bước công việc TodoTask.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_UpdateTaskStageRequest : In_UpdateTaskStageRequest
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(Backlog|Todo|InProgress|Testing|Review|Done|Rejected|Cancelled)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Trạng thái đích")]
        public string TargetStatus { get; set; } = string.Empty;

        [Required]
        [StringLength(12)]
        public string ChangedByEmployeeId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? TesterEmployeeId { get; set; }

        [RegularExpression("^(Pending|Passed|Failed)?$")]
        public string? TestResult { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
