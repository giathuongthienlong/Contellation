// Thêm mới: Thực thể chế độ công ánh xạ bảng [WorkRegime] (A4).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("WorkRegime", Schema = "dbo")]
    public sealed class En_WorkRegime : En_TenantEntity<string>, In_WorkRegime
    {
        [SqlKey]
        [Required]
        [StringLength(20)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string RegimeCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string DisplayName { get; set; } = string.Empty;

        [Range(1, 24)]
        public decimal StandardHoursPerDay { get; set; } = 8m;

        [Range(1, 31)]
        public decimal StandardDaysPerMonth { get; set; } = 22m;

        [Range(0, 120)]
        public int AllowedLateMinutes { get; set; }

        [Range(0, 120)]
        public int AllowedEarlyLeaveMinutes { get; set; }

        [StringLength(30)]
        public string WorkDaysOfWeek { get; set; } = "Mon,Tue,Wed,Thu,Fri";

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsDefault { get; set; }
    }
}
