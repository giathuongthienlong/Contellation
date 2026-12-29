// Thêm mới: Thực thể kỳ đánh giá định kỳ ánh xạ bảng [PerformanceReviewCycle].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("PerformanceReviewCycle", Schema = "dbo")]
    public sealed class En_PerformanceReviewCycle : En_TenantEntity<string>, In_PerformanceReviewCycle
    {
        [Required]
        [StringLength(150)]
        public string CycleName { get; set; } = string.Empty;

        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(3);

        [StringLength(20)]
        public string Status { get; set; } = "Open";
    }
}
