using DTO.HRM;

namespace Contellation.API.Middleware
{
    public static class HrmHttpContextExtensions
    {
        public const string PrincipalItemKey = "HrmJwtPrincipal";

        public static HrmJwtPrincipal? GetHrmPrincipal(this HttpContext context)
            => context.Items.TryGetValue(PrincipalItemKey, out object? val) ? val as HrmJwtPrincipal : null;
    }
}
