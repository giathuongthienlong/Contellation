// Thêm mới: Thực thể hồ sơ ứng viên ánh xạ bảng [CandidateApplication].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("CandidateApplication", Schema = "dbo", ViewName = "vw_RecruitmentDetail")]
    public sealed class En_CandidateApplication : En_TenantEntity<int>, In_CandidateApplication
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string IdJobPosting { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(30)]
        public string? Phone { get; set; }

        [StringLength(30)]
        public string Stage { get; set; } = "Applied";

        [Range(0, 10)]
        public decimal? InterviewScore { get; set; }

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
