using DTO.Interfaces.Configs;
using System.ComponentModel.DataAnnotations;

namespace DTO.Configs
{
    /// <summary>
    /// Cấu hình phát hành và xác thực JWT thuần .NET BCL (HMAC-SHA256) cho HRM API.
    /// </summary>
    public class En_JwtOptions : In_JwtOptions
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Khóa bí mật JWT")]
        public string SecretKey { get; set; } = string.Empty;

        public string Issuer { get; set; } = "Contellation.HRM.API";
        public string Audience { get; set; } = "Contellation.HRM.Client";
        public int AccessTokenMinutes { get; set; } = 60;
        public int RefreshTokenDays { get; set; } = 7;
    }
}
