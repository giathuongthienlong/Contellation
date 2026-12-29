// Thêm mới: Ngoại lệ chuẩn cho tầng HTTP client WPF, giữ mã HTTP và thông điệp tiếng Việt từ Contellation.API.
namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Ngoại lệ phát sinh khi gọi Contellation.API thất bại hoặc API trả về Success = false.
    /// </summary>
    public sealed class HrmApiException : Exception
    {
        /// <summary>Mã trạng thái HTTP (ví dụ 400, 401, 403, 423, 429, 500; 0 nếu lỗi kết nối mạng).</summary>
        public int StatusCode { get; }

        /// <summary>Mã lỗi nghiệp vụ từ API nếu có.</summary>
        public string? ErrorCode { get; }

        public HrmApiException(string message, int statusCode = 0, string? errorCode = null, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
        }
    }
}
