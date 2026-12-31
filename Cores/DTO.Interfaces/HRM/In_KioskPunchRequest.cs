// Thêm mới: Interface DTO yêu cầu đăng nhập nhanh để chấm công trực tiếp trên màn hình Kiosk Desktop.
namespace DTO.Interfaces.HRM
{
    public interface In_KioskPunchRequest
    {
        string UsernameOrEmail { get; set; }
        string Password { get; set; }
        string Action { get; set; }
        string? Note { get; set; }
    }
}
