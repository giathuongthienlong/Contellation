// Thêm mới: Thực thể máy chấm công ánh xạ bảng [AttendanceDevice].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendanceDevice", Schema = "dbo")]
    public sealed class En_AttendanceDevice : En_TenantEntity<string>, In_AttendanceDevice
    {
        [SqlKey]
        [Required]
        [StringLength(20)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string DeviceCode { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string DeviceName { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(ZKTeco|FileImport)$")]
        public string Protocol { get; set; } = "ZKTeco";

        [StringLength(64)]
        public string? IpAddress { get; set; }

        [Range(1, 65535)]
        public int Port { get; set; } = 4370;

        [StringLength(64)]
        public string? SerialNumber { get; set; }

        [StringLength(200)]
        public string? Location { get; set; }

        public int CommKey { get; set; }

        [Range(1, 1440)]
        public int SyncIntervalMinutes { get; set; } = 30;

        public bool AutoSyncEnabled { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? LastSyncAt { get; set; }

        [StringLength(20)]
        public string? LastSyncStatus { get; set; }

        [StringLength(500)]
        public string? LastError { get; set; }
    }
}
