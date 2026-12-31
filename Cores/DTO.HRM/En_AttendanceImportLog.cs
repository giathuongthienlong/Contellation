// Thêm mới: Thực thể lịch sử đồng bộ / nhập dữ liệu chấm công [AttendanceImportLog].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendanceImportLog", Schema = "dbo")]
    public sealed class En_AttendanceImportLog : En_TenantEntity<long>, In_AttendanceImportLog
    {
        [SqlKey]
        [SqlIdentity]
        public override long Id { get; set; }

        [StringLength(20)]
        public string? DeviceId { get; set; }

        [Required]
        [RegularExpression("^(DeviceSync|FileImport)$")]
        public string SourceType { get; set; } = "DeviceSync";

        [StringLength(200)]
        public string? SourceName { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.Now;
        public DateTime? FinishedAt { get; set; }
        public int TotalRows { get; set; }
        public int ImportedRows { get; set; }
        public int DuplicateRows { get; set; }
        public int FailedRows { get; set; }

        [Required]
        [RegularExpression("^(Success|Partial|Failed)$")]
        public string Status { get; set; } = "Success";

        public string? ErrorSummary { get; set; }
    }
}
