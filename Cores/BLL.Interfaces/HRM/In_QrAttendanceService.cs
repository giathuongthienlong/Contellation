// Thêm mới: Interface Service quản lý phiên QR đăng nhập Desktop, QR chấm công xoay vòng, chấm công Wi-Fi/Kiosk và tổng hợp Mobile.
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_QrAttendanceService
    {
        // A3: QR đăng nhập Desktop
        Task<object> CreateDesktopLoginQrAsync(In_QrLoginCreateRequest request, CancellationToken ct = default);
        Task<object> PollDesktopLoginQrAsync(string token, string? remoteIp, CancellationToken ct = default);
        Task ApproveDesktopLoginQrAsync(HrmJwtPrincipal principal, In_QrApproveRequest request, CancellationToken ct = default);

        // B2: QR chấm công xoay vòng + chấm công QR / Wi-Fi / Kiosk
        Task<object> IssueCheckInQrAsync(HrmJwtPrincipal principal, CancellationToken ct = default);
        Task<object> RecordMobileOrKioskPunchAsync(HrmJwtPrincipal principal, In_MobileCheckInRequest request, string? remoteIp, CancellationToken ct = default);
        Task<object> RecordKioskLoginPunchAsync(In_KioskPunchRequest request, string? remoteIp, string? userAgent, CancellationToken ct = default);

        // B3: Tổng hợp thông tin cá nhân, phép năm còn lại, số ngày công đã chấm
        Task<In_MobileAttendanceSummary> GetMobileSummaryAsync(HrmJwtPrincipal principal, CancellationToken ct = default);
    }
}
