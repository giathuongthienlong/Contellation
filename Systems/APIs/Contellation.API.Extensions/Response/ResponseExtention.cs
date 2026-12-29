using DTO.Response;

namespace Contellation.API.Extensions.Response
{
    public static class ResponseExtention<T>
    {
        public static ApiResponse<T> Ok(T? data, string message = "Thành công.")
            => new() { Success = true, Message = message, Data = data };

        public static ApiResponse<T> Fail(string message, string? errorCode = null, IReadOnlyList<string>? errors = null)
            => new() { Success = false, Message = message, ErrorCode = errorCode, Errors = errors };
    }
}
