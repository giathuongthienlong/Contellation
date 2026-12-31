// Thêm mới: DTO yêu cầu nhập nhật ký chấm công từ file CSV/TXT.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_AttendanceFileImportRequest : In_AttendanceFileImportRequest
    {
        [StringLength(20)]
        public string? DeviceId { get; set; }

        [Required]
        [StringLength(200)]
        public string FileName { get; set; } = "punches.csv";

        [Required]
        public string FileContent { get; set; } = string.Empty;
    }
}
