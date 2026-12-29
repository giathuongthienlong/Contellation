// Thêm mới: Thực thể ghi danh đào tạo ánh xạ bảng [TrainingEnrollment].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("TrainingEnrollment", Schema = "dbo", ViewName = "vw_TrainingEnrollmentDetail")]
    public sealed class En_TrainingEnrollment : En_TenantEntity<int>, In_TrainingEnrollment
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string IdCourse { get; set; } = string.Empty;

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [StringLength(20)]
        public string EnrollmentStatus { get; set; } = "Enrolled";

        [Range(0, 100)]
        public decimal? Score { get; set; }

        public bool CertificateIssued { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
