// Thêm mới: Khung phản hồi API chuẩn hóa (ApiResponse<T>), phân trang và lớp cấu hình kết nối CSDL/JWT cho phân hệ HRM.
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    /// <summary>
    /// Khung phản hồi chuẩn cho toàn bộ endpoint HRM API.
    /// </summary>
    //public sealed class ApiResponse<T>
    //{
    //    public bool Success { get; set; }
    //    public string Message { get; set; } = string.Empty;
    //    public string? ErrorCode { get; set; }
    //    public T? Data { get; set; }
    //    public IReadOnlyList<string>? Errors { get; set; }

    //    public static ApiResponse<T> Ok(T? data, string message = "Thành công.")
    //        => new() { Success = true, Message = message, Data = data };

    //    public static ApiResponse<T> Fail(string message, string? errorCode = null, IReadOnlyList<string>? errors = null)
    //        => new() { Success = false, Message = message, ErrorCode = errorCode, Errors = errors };
    //}

    /// <summary>
    /// Cấu hình kết nối 2 cơ sở dữ liệu [HRM] và [UserManagement] (hỗ trợ cả SQL Auth và Windows Auth qua Contellation.Genaral.Servers).
    /// </summary>
    //public sealed class HrmDatabaseOptions
    //{
    //    public string Server { get; set; } = "GIALONG\\GIALONG";
    //    public string HrmDatabase { get; set; } = "HRM";
    //    public string UserManagementDatabase { get; set; } = "UserManagement";
    //    public bool UseWindowsAuthentication { get; set; } = true;
    //    public string? UserName { get; set; }
    //    public string? Password { get; set; }
    //    public bool TrustServerCertificate { get; set; } = true;
    //    public bool Encrypt { get; set; } = true;
    //    public int ConnectTimeoutSeconds { get; set; } = 15;
    //    public int CommandTimeoutSeconds { get; set; } = 30;
    //}

    /// <summary>
    /// Cấu hình phát hành và xác thực JWT thuần .NET BCL (HMAC-SHA256) cho HRM API.
    /// </summary>
    //public sealed class HrmJwtOptions
    //{
    //    [Required(ErrorMessage = "{0} không được để trống.")]
    //    [Display(Name = "Khóa bí mật JWT")]
    //    public string SecretKey { get; set; } = string.Empty;

    //    public string Issuer { get; set; } = "Contellation.HRM.API";
    //    public string Audience { get; set; } = "Contellation.HRM.Client";
    //    public int AccessTokenMinutes { get; set; } = 60;
    //    public int RefreshTokenDays { get; set; } = 7;
    //}
}
