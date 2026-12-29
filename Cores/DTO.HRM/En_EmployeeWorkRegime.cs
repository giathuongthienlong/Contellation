// Thêm mới: Thực thể gán chế độ công nhân sự ánh xạ bảng [EmployeeWorkRegime] (A4).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeWorkRegime", Schema = "dbo", ViewName = "vw_EmployeeWorkRegimeDetail")]
    public sealed class En_EmployeeWorkRegime : En_TenantEntity<int>, In_EmployeeWorkRegime
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string WorkRegimeId { get; set; } = string.Empty;

        public DateTime EffectiveFrom { get; set; } = DateTime.Today;
        public DateTime? EffectiveTo { get; set; }

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
