// Thêm mới: Attribute kiểm tra quyền truy cập phân hệ (Shared Project: HRM, CRM...) từ JWT Principal sau khi đăng nhập.
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Contellation.API.Authentication.Attribute
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class ContellationModuleAttribute : System.Attribute, IAsyncActionFilter
    {
        public string ModuleCode { get; }

        public ContellationModuleAttribute(string moduleCode)
        {
            ModuleCode = moduleCode;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            HrmJwtPrincipal? principal = context.HttpContext.GetHrmPrincipal();
            if (principal is null)
            {
                context.Result = new UnauthorizedObjectResult(
                    ResponseExtention<object>.Fail("Yêu cầu đăng nhập trước khi truy cập phân hệ.", "UNAUTHORIZED"));
                return;
            }

            // Tài khoản SYS_ADMIN được phép truy cập toàn bộ các phân hệ.
            bool isSysAdmin = principal.Roles.Any(r => string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase));
            bool hasModule = isSysAdmin || principal.AllowedModules.Any(m => string.Equals(m, ModuleCode, StringComparison.OrdinalIgnoreCase));

            if (!hasModule)
            {
                context.Result = new ObjectResult(
                    ResponseExtention<object>.Fail($"Tài khoản không có quyền sử dụng phân hệ '{ModuleCode}'.", "MODULE_FORBIDDEN"))
                {
                    StatusCode = 403
                };
                return;
            }

            await next().ConfigureAwait(false);
        }
    }
}
