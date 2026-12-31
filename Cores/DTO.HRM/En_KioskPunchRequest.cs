// Thêm mới: DTO yêu cầu đăng nhập nhanh để chấm công trực tiếp trên màn hình Kiosk.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_KioskPunchRequest : In_KioskPunchRequest
    {
        [Required]
        [StringLength(100)]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(Auto|CheckIn|CheckOut)$")]
        public string Action { get; set; } = "Auto";

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
