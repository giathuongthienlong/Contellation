using BLL.Interfaces;
using DTO.HRM;

namespace Contellation.API.Middleware
{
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
}
