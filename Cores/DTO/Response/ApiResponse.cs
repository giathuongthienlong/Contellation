using DTO.Interfaces.Configs;

namespace DTO.Response
{
    /// <summary>
    /// Khung phản hồi chuẩn cho toàn bộ endpoint API.
    /// </summary>
    public sealed class ApiResponse<T> : In_ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ErrorCode { get; set; }
        public T? Data { get; set; }
        public IReadOnlyList<string>? Errors { get; set; }
    }
}
