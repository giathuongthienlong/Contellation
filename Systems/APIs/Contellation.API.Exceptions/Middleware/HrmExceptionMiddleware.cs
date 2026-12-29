using BLL.Exceptions;
using Contellation.API.Extensions.Response;
using Contellation.Genaral.Servers.Tds;
using DTO.Response;
using System.Text.Json;

namespace Contellation.API.Middleware
{
    /// <summary>
    /// Chuyển đổi toàn bộ ngoại lệ nghiệp vụ / SQL Server / hệ thống sang khung JSON <see cref="ApiResponse{T}"/>.
    /// </summary>
    public sealed class HrmExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<HrmExceptionMiddleware> _logger;

        public HrmExceptionMiddleware(RequestDelegate next, ILogger<HrmExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (HrmBusinessException ex)
            {
                await WriteErrorAsync(context, ex.StatusCode, ex.Message, ex.ErrorCode, ex.Errors);
            }
            catch (SqlServerException ex)
            {
                _logger.LogError(ex, "Lỗi SQL Server khi xử lý yêu cầu HRM API.");
                await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                    $"Lỗi cơ sở dữ liệu SQL Server: {ex.Message}", "SQL_SERVER_ERROR", null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi không mong muốn trên HRM API.");
                await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                    "Đã xảy ra lỗi hệ thống trong quá trình xử lý.", "INTERNAL_ERROR", null);
            }
        }

        private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message, string errorCode, IReadOnlyList<string>? errors)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";
            ApiResponse<object> payload = ResponseExtention<object>.Fail(message, errorCode, errors);
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
    }
}
