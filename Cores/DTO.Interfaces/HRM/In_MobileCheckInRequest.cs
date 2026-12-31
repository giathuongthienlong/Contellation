// Thêm mới: Interface DTO yêu cầu chấm công qua QR xoay vòng, Wi-Fi nội bộ hoặc Kiosk.
namespace DTO.Interfaces.HRM
{
    public interface In_MobileCheckInRequest
    {
        string Mode { get; set; }
        string Action { get; set; }
        string? QrToken { get; set; }
        string? WifiSsid { get; set; }
        string? WifiBssid { get; set; }
        string? Note { get; set; }
    }
}
