// Thêm mới: Thực thể phiếu đánh giá định kỳ ánh xạ bảng [PerformanceReview].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("PerformanceReview", Schema = "dbo", ViewName = "vw_PerformanceReviewDetail")]
    public sealed class En_PerformanceReview : En_TenantEntity<int>, In_PerformanceReview
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string IdCycle { get; set; } = string.Empty;

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string? ReviewerId { get; set; }

        [Range(0, 10)]
        public decimal? SelfScore { get; set; }

        [Range(0, 10)]
        public decimal? ManagerScore { get; set; }

        [Range(0, 10)]
        public decimal? FinalScore { get; set; }

        [StringLength(1000)]
        public string? Summary { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Draft";
    }
}
