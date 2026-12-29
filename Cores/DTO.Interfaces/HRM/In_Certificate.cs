// Thêm mới: Interface chứng chỉ nhân sự ánh xạ bảng [Catificate].
namespace DTO.Interfaces.HRM
{
    public interface In_Certificate
    {
        int IsOnly { get; set; }
        string IdEmployee { get; set; }
        string DisplayName { get; set; }
        string? CertificateCode { get; set; }
        string? Provider { get; set; }
        string? ScoreOrRank { get; set; }
        DateTime? StartDate { get; set; }
        DateTime? EndDate { get; set; }
    }
}
