// Thêm mới: Attribute phân quyền mức Endpoint kiểm tra trực tiếp ma trận Menu - API trong [UserManagement] (A7).
using BLL.Interfaces.Authentication;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Contellation.API.Authentication.Attribute
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class ContellationEndpointAuthorizeAttribute : System.Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            HrmJwtPrincipal? principal = context.HttpContext.GetHrmPrincipal();
            if (principal is null)
            {
                context.Result = new UnauthorizedObjectResult(
                    ResponseExtention<object>.Fail("Yêu cầu đăng nhập trước khi gọi API.", "UNAUTHORIZED"));
                return;
            }

            In_MenuAuthorizationService? menuService = context.HttpContext.RequestServices.GetService<In_MenuAuthorizationService>();
            if (menuService is not null)
            {
                string method = context.HttpContext.Request.Method;
                string route = context.ActionDescriptor.AttributeRouteInfo?.Template ?? context.HttpContext.Request.Path.Value ?? string.Empty;
                var check = await menuService.CheckEndpointAccessAsync(principal, method, route, context.HttpContext.RequestAborted).ConfigureAwait(false);
                if (!check.IsAllowed)
                {
                    context.Result = new ObjectResult(
                        ResponseExtention<object>.Fail($"Không có quyền gọi endpoint [{method}] {route} ({check.Reason}).", "ENDPOINT_FORBIDDEN"))
                    {
                        StatusCode = 403
                    };
                    return;
                }
            }

            await next().ConfigureAwait(false);
        }
    }
}
