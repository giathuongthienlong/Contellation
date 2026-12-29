// Thêm mới: Interface hồ sơ ứng viên theo các vòng tuyển dụng.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_CandidateApplication : In_TenantEntity<int>
    {
        string IdJobPosting { get; set; }
        string FullName { get; set; }
        string? Email { get; set; }
        string? Phone { get; set; }
        string Stage { get; set; }
        decimal? InterviewScore { get; set; }
        string? Note { get; set; }
    }
}
