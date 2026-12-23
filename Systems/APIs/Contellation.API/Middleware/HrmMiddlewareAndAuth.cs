// Thêm mới: Middleware xử lý ngoại lệ chuẩn ApiResponse<T>, middleware giải mã JWT HS256 thuần .NET BCL
// và thuộc tính [HrmAuthorize("...")] kiểm tra quyền trực tiếp qua sp_CheckUserPermission (gắn với SQL Server Roles).
using System.Text.Json;
using BLL.HRM;
using Contellation.Genaral.Servers.Tds;
using DTO.HRM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Contellation.API.Middleware
{
    public static class HrmHttpContextExtensions
    {
        public const string PrincipalItemKey = "HrmJwtPrincipal";

        public static HrmJwtPrincipal? GetHrmPrincipal(this HttpContext context)
            => context.Items.TryGetValue(PrincipalItemKey, out object? val) ? val as HrmJwtPrincipal : null;
    }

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
            ApiResponse<object> payload = ApiResponse<object>.Fail(message, errorCode, errors);
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
    }

    /// <summary>
    /// Giải mã và xác thực Bearer JWT thuần .NET BCL rồi gắn <see cref="HrmJwtPrincipal"/> vào <see cref="HttpContext.Items"/>.
    /// </summary>
    public sealed class HrmJwtMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly In_HrmJwtService _jwtService;

        public HrmJwtMiddleware(RequestDelegate next, In_HrmJwtService jwtService)
        {
            _next = next;
            _jwtService = jwtService;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string? authHeader = context.Request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                string token = authHeader["Bearer ".Length..].Trim();
                HrmJwtPrincipal? principal = _jwtService.ValidateAccessToken(token);
                if (principal is not null)
                {
                    context.Items[HrmHttpContextExtensions.PrincipalItemKey] = principal;
                }
            }

            await _next(context);
        }
    }

    /// <summary>
    /// Bộ lọc phân quyền cho HRM API: yêu cầu JWT hợp lệ và (nếu chỉ định <see cref="PermissionCode"/>)
    /// kiểm tra trực tiếp quyền thực tế qua <see cref="In_AuthService.CheckPermissionAsync"/> (liên kết SQL Server Roles).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HrmAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public string? PermissionCode { get; }

        public HrmAuthorizeAttribute(string? permissionCode = null)
        {
            PermissionCode = permissionCode;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            HrmJwtPrincipal? principal = context.HttpContext.GetHrmPrincipal();
            if (principal is null)
            {
                context.Result = new JsonResult(ApiResponse<object>.Fail("Bạn cần đăng nhập để truy cập tài nguyên này.", "UNAUTHORIZED"))
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                };
                return;
            }

            if (string.IsNullOrWhiteSpace(PermissionCode))
                return;

            In_AuthService? authService = context.HttpContext.RequestServices.GetService<In_AuthService>();
            if (authService is null)
            {
                context.Result = new JsonResult(ApiResponse<object>.Fail("Không tìm thấy dịch vụ phân quyền.", "AUTH_SERVICE_MISSING"))
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
                return;
            }

            UserPermissionCheckDto check = await authService.CheckPermissionAsync(
                principal.UserId, PermissionCode, null, context.HttpContext.RequestAborted);

            if (!check.IsAllowed)
            {
                context.Result = new JsonResult(ApiResponse<object>.Fail(
                    $"Tài khoản không có quyền '{PermissionCode}' (Nguồn quyết định: {check.DecisionSource}).",
                    "FORBIDDEN"))
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
