// Thêm mới: Thực thể đơn tăng ca ánh xạ bảng [OvertimeRequest].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("OvertimeRequest", Schema = "dbo")]
    public sealed class En_OvertimeRequest : In_OvertimeRequest
    {
        [SqlKey]
        [SqlIdentity]
        public long OvertimeRequestId { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        public DateTime WorkDate { get; set; }
        public TimeSpan FromTime { get; set; }
        public TimeSpan ToTime { get; set; }

        [Range(0.5, 16, ErrorMessage = "{0} phải từ 0.5 đến 16 giờ.")]
        [Display(Name = "Số giờ tăng ca")]
        public decimal OvertimeHours { get; set; }

        [RegularExpression("^(Weekday|Weekend|Holiday)$", ErrorMessage = "{0} phải là Weekday/Weekend/Holiday.")]
        [Display(Name = "Loại ngày tăng ca")]
        public string OvertimeType { get; set; } = "Weekday";

        public bool IsNightOvertime { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public string Status { get; set; } = "Pending";
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
