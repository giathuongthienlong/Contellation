// Thêm mới: Thực thể bản ghi quẹt chấm công gốc dùng chống trùng [AttendanceRawPunch].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendanceRawPunch", Schema = "dbo")]
    public sealed class En_AttendanceRawPunch : En_TenantEntity<long>, In_AttendanceRawPunch
    {
        [SqlKey]
        [SqlIdentity]
        public override long Id { get; set; }

        [StringLength(20)]
        public string? DeviceId { get; set; }

        [Required]
        [StringLength(50)]
        public string DeviceUserId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? IdEmployee { get; set; }

        public DateTime PunchTime { get; set; }

        [Required]
        [StringLength(20)]
        public string PunchState { get; set; } = "Auto";

        [StringLength(30)]
        public string? VerifyMode { get; set; }

        [Required]
        [StringLength(64)]
        public string PunchHash { get; set; } = string.Empty;

        public long? ImportLogId { get; set; }
        public long? AttendanceId { get; set; }
    }
}
