// Thêm mới: DTO yêu cầu chấm công qua QR, Wi-Fi nội bộ hoặc Kiosk.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_MobileCheckInRequest : In_MobileCheckInRequest
    {
        [Required]
        [RegularExpression("^(QR|Wifi|Kiosk)$")]
        public string Mode { get; set; } = "QR";

        [Required]
        [RegularExpression("^(Auto|CheckIn|CheckOut)$")]
        public string Action { get; set; } = "Auto";

        [StringLength(128)]
        public string? QrToken { get; set; }

        [StringLength(100)]
        public string? WifiSsid { get; set; }

        [StringLength(32)]
        public string? WifiBssid { get; set; }

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
