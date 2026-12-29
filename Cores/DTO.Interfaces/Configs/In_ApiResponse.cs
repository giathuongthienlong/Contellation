using DTO.Response;

namespace DTO.Interfaces.Configs
{
    public interface In_ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string? ErrorCode { get; set; }
        public T? Data { get; set; }
        public IReadOnlyList<string>? Errors { get; set; }
    }
}
