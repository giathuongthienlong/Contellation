using DTO.Interfaces.Authentication;
using BLL.Interfaces;
using Contellation.API.Extensions.Response;
using DTO.HRM;
using DTO.Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Contellation.API.Middleware
{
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
                context.Result = new JsonResult(ResponseExtention<object>.Fail("Bạn cần đăng nhập để truy cập tài nguyên này.", "UNAUTHORIZED"))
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
                context.Result = new JsonResult(ResponseExtention<object>.Fail("Không tìm thấy dịch vụ phân quyền.", "AUTH_SERVICE_MISSING"))
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
                return;
            }

            In_UserPermissionCheck check = await authService.CheckPermissionAsync(
                principal.UserId, PermissionCode, null, context.HttpContext.RequestAborted);

            if (!check.IsAllowed)
            {
                context.Result = new JsonResult(ResponseExtention<object>.Fail(
                    $"Tài khoản không có quyền '{PermissionCode}' (Nguồn quyết định: {check.DecisionSource}).",
                    "FORBIDDEN"))
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
