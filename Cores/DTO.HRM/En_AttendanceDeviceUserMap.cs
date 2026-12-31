// Thêm mới: Thực thể ánh xạ mã người dùng máy chấm công sang nhân sự [AttendanceDeviceUserMap].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("AttendanceDeviceUserMap", Schema = "dbo")]
    public sealed class En_AttendanceDeviceUserMap : En_TenantEntity<long>, In_AttendanceDeviceUserMap
    {
        [SqlKey]
        [SqlIdentity]
        public override long Id { get; set; }

        [Required]
        [StringLength(20)]
        public string DeviceId { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string DeviceUserId { get; set; } = string.Empty;

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Note { get; set; }
    }
}
