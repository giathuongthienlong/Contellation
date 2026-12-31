// Thêm mới: Interface DTO yêu cầu tạo phiên QR đăng nhập Desktop.
namespace DTO.Interfaces.HRM
{
    public interface In_QrLoginCreateRequest
    {
        string? RequestedCompanyId { get; set; }
        string? ClientInfo { get; set; }
    }
}
