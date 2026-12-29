// Thêm mới: Thực thể đơn từ chấm công hợp nhất mở rộng ánh xạ bảng [AttendanceRequest] (A2).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendanceRequest", Schema = "dbo", ViewName = "vw_AttendanceRequestDetail")]
    public sealed class En_AttendanceRequest : En_TenantEntity<long>, In_AttendanceRequest
    {
        [SqlKey]
        [SqlIdentity]
        public override long Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(LATE_ARRIVAL|EARLY_LEAVE|ONLINE_WFH|BUSINESS_TRIP|ATTENDANCE_CONFIRM|ROTATIONAL_LEAVE|RESIGNATION|WORK_SUSPENSION|LEAVE|OVERTIME)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Loại đơn từ")]
        public string RequestType { get; set; } = "LATE_ARRIVAL";

        [StringLength(10)]
        public string? LeaveTypeId { get; set; }

        public DateTime FromDateTime { get; set; } = DateTime.Now;
        public DateTime ToDateTime { get; set; } = DateTime.Now;

        [Range(0, 744)]
        public decimal DurationHours { get; set; }

        [Range(0, 365)]
        public decimal TotalDays { get; set; }

        [StringLength(200)]
        public string? Location { get; set; }

        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        [StringLength(500)]
        public string? AttachmentUrl { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [StringLength(12)]
        public string? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }

        [StringLength(500)]
        public string? ApprovalNote { get; set; }

        [StringLength(20)]
        public string? PeriodId { get; set; }
    }
}
