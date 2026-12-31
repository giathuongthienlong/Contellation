// Thêm mới: Interface DTO yêu cầu phê duyệt phiên QR đăng nhập Desktop từ ứng dụng Mobile.
namespace DTO.Interfaces.HRM
{
    public interface In_QrApproveRequest
    {
        string Token { get; set; }
        string? CompanyId { get; set; }
    }
}
