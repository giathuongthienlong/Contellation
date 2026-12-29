// Thêm mới: Thực thể tin tuyển dụng ánh xạ bảng [JobPosting].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("JobPosting", Schema = "dbo")]
    public sealed class En_JobPosting : En_TenantEntity<string>, In_JobPosting
    {
        [StringLength(50)]
        public string? IdDepartment { get; set; }

        [StringLength(50)]
        public string? IdPosition { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Range(1, 500)]
        public int Headcount { get; set; } = 1;

        [StringLength(20)]
        public string Status { get; set; } = "Open";

        public DateTime OpenDate { get; set; } = DateTime.Today;
        public DateTime? CloseDate { get; set; }
    }
}
