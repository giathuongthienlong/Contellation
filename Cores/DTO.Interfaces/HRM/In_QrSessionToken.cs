// Thêm mới: Interface DTO ánh xạ bảng [QrSessionToken] quản lý phiên QR đăng nhập Desktop và QR chấm công xoay vòng.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_QrSessionToken : In_TenantEntity<string>
    {
        string Purpose { get; set; }
        string Status { get; set; }
        string? RequestedCompanyId { get; set; }
        string? ApprovedUserId { get; set; }
        string? ApprovedEmployeeId { get; set; }
        string? ApprovedUsername { get; set; }
        string? ClientInfo { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime ExpiresAt { get; set; }
        DateTime? ApprovedAt { get; set; }
        DateTime? ConsumedAt { get; set; }
    }
}
