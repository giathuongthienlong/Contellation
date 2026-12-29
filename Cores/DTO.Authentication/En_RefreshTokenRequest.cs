// Thêm mới: DTO yêu cầu làm mới phiên / đăng xuất, triển khai In_RefreshTokenRequest.
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    public sealed class En_RefreshTokenRequest : In_RefreshTokenRequest
    {
        [Required(ErrorMessage = "Refresh token không được để trống.")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
