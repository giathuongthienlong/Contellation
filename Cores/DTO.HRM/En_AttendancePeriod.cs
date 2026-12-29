// Thêm mới: Thực thể kỳ công ánh xạ bảng [AttendancePeriod] (A3).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendancePeriod", Schema = "dbo", ViewName = "vw_AttendancePeriodDetail")]
    public sealed class En_AttendancePeriod : En_TenantEntity<string>, In_AttendancePeriod
    {
        [SqlKey]
        [Required]
        [StringLength(20)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string PeriodName { get; set; } = string.Empty;

        [Range(2000, 2100)]
        public int PeriodYear { get; set; } = DateTime.Today.Year;

        [Range(1, 12)]
        public int PeriodMonth { get; set; } = DateTime.Today.Month;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        [RegularExpression("^(Open|Locked|Closed)$")]
        public string Status { get; set; } = "Open";

        [StringLength(50)]
        public string? LockedBy { get; set; }

        public DateTime? LockedAt { get; set; }

        [StringLength(500)]
        public string? LockNote { get; set; }
    }
}
