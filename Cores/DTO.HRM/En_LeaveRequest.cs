// Thêm mới: Thực thể đơn nghỉ phép ánh xạ bảng [LeaveRequest].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("LeaveRequest", Schema = "dbo")]
    public sealed class En_LeaveRequest : In_LeaveRequest
    {
        [SqlKey]
        [SqlIdentity]
        public long LeaveRequestId { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string LeaveTypeId { get; set; } = string.Empty;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        [Range(0.25, 365, ErrorMessage = "{0} phải nằm trong khoảng 0.25 - 365 ngày.")]
        [Display(Name = "Số ngày nghỉ")]
        public decimal TotalDays { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public string Status { get; set; } = "Pending";
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
