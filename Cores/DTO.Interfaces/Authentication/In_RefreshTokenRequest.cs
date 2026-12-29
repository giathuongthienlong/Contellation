// Thêm mới: Interface yêu cầu làm mới phiên / đăng xuất theo chuẩn 1 file 1 kiểu.
namespace DTO.Interfaces.Authentication
{
    public interface In_RefreshTokenRequest
    {
        string RefreshToken { get; set; }
    }
}
