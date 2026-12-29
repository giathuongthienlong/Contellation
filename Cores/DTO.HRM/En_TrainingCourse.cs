// Thêm mới: Thực thể khóa đào tạo ánh xạ bảng [TrainingCourse].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("TrainingCourse", Schema = "dbo")]
    public sealed class En_TrainingCourse : En_TenantEntity<string>, In_TrainingCourse
    {
        [Required]
        [StringLength(50)]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(150)]
        public string? Trainer { get; set; }

        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime? EndDate { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Planned";
    }
}
