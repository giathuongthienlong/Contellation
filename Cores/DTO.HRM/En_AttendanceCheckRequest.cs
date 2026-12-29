// Thêm mới: Thực thể yêu cầu chấm công vào/ra ca.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_AttendanceCheckRequest : In_AttendanceCheckRequest
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(15)]
        [Display(Name = "Mã ca làm việc")]
        public string ShiftId { get; set; } = string.Empty;

        public DateTime? WorkDate { get; set; }

        [RegularExpression("^(Fingerprint|FaceId|GPS|QR|Manual)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Phương thức chấm công")]
        public string CheckInMethod { get; set; } = "Manual";

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
