// Thêm mới: Interface ghi danh & kết quả khóa đào tạo.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_TrainingEnrollment : In_TenantEntity<int>
    {
        string IdCourse { get; set; }
        string IdEmployee { get; set; }
        string EnrollmentStatus { get; set; }
        decimal? Score { get; set; }
        bool CertificateIssued { get; set; }
        DateTime? CompletedAt { get; set; }
    }
}
