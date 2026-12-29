// Thêm mới: Thực thể chứng chỉ nhân sự ánh xạ bảng [Catificate].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("Catificate", Schema = "dbo")]
    public sealed class En_Certificate : In_Certificate
    {
        [SqlKey]
        [SqlIdentity]
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? CertificateCode { get; set; }
        public string? Provider { get; set; }
        public string? ScoreOrRank { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
