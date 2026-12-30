using BLL.Interfaces;
// Thêm mới: Dùng SqlTenantScope/SqlTenantScopeAccessor để truyền phạm vi công ty của request xuống tầng DAL.
using Contellation.General.Interfaces.Server;
using DTO.Authentication;
using DTO.HRM;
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

        // Thay đổi: Nhận In_AuthService (scoped) qua tham số InvokeAsync vì middleware là singleton.
        public async Task InvokeAsync(HttpContext context, In_AuthService authService)
        {
            string? authHeader = context.Request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                string token = authHeader["Bearer ".Length..].Trim();
                HrmJwtPrincipal? principal = _jwtService.ValidateAccessToken(token);
                if (principal is not null)
                {
                    context.Items[HrmHttpContextExtensions.PrincipalItemKey] = principal;
                    // Thêm mới: Gắn phạm vi công ty của request để DAL/bộ sinh truy vấn tự lọc theo công ty đang làm việc.
                    SqlTenantScopeAccessor.Current = await BuildTenantScopeAsync(context, principal, authService).ConfigureAwait(false);
                }
            }

            try
            {
                await _next(context);
            }
            finally
            {
                // Thêm mới: Xóa phạm vi sau khi request kết thúc để không rò sang request khác dùng lại luồng.
                SqlTenantScopeAccessor.Current = null;
            }
        }
    
        // Sửa: Công ty mẹ mặc định được đọc cả dữ liệu các công ty con nằm trong danh sách cmps được cấp quyền (trừ khi client truyền rõ includeSubsidiaries=false).
        // - Công ty con không có công ty trực thuộc nên chỉ đọc được chính mình.
        // - Phạm vi ghi (write) luôn chỉ giới hạn ở công ty đang làm việc (active), chặn công ty mẹ chỉnh sửa dữ liệu công ty con.
        private static async Task<SqlTenantScope> BuildTenantScopeAsync(HttpContext context, HrmJwtPrincipal principal, In_AuthService authService)
        {
            string active = principal.ActiveCompanyId?.Trim() ?? string.Empty;
            var allowed = new HashSet<string>(
                (principal.AllowedCompanyIds ?? new List<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var write = new List<string>();
            if (active.Length > 0 && allowed.Contains(active))
                write.Add(active);

            var read = new List<string>(write);
            if (read.Count > 0 && !ExplicitlyExcludesSubsidiaries(context.Request))
            {
                List<En_Company> companies = await authService.GetAccessibleCompaniesAsync(principal.UserId, context.RequestAborted).ConfigureAwait(false);
                En_Company? activeCompany = companies.FirstOrDefault(c => string.Equals(c.Id, active, StringComparison.OrdinalIgnoreCase));
                if (activeCompany is not null)
                {
                    string prefix = NormalizePath(activeCompany.HierarchyPath, activeCompany.Id);
                    foreach (En_Company c in companies)
                    {
                        if (!allowed.Contains(c.Id) || read.Contains(c.Id, StringComparer.OrdinalIgnoreCase))
                            continue;
                        string path = NormalizePath(c.HierarchyPath, c.Id);
                        if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                            read.Add(c.Id);
                    }
                }
            }

            return new SqlTenantScope(active, read, write);
        }

        // Sửa: Mặc định gộp công ty con khi đọc; chỉ tắt nếu client truyền rõ ?includeSubsidiaries=false hoặc header X-Include-Subsidiaries: false.
        private static bool ExplicitlyExcludesSubsidiaries(HttpRequest request)
        {
            string? q = request.Query["includeSubsidiaries"].FirstOrDefault();
            string? h = request.Headers["X-Include-Subsidiaries"].FirstOrDefault();
            return IsFalse(q) || IsFalse(h);
        }

        private static bool IsFalse(string? value)
            => string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) || value == "0";

        // Thêm mới: Chuẩn hóa HierarchyPath về dạng /A/B/ để so khớp tiền tố cây công ty.
        private static string NormalizePath(string? hierarchyPath, string id)
        {
            string path = string.IsNullOrWhiteSpace(hierarchyPath) || hierarchyPath.Trim() == "/" ? "/" + id + "/" : hierarchyPath.Trim();
            if (!path.StartsWith('/')) path = "/" + path;
            if (!path.EndsWith('/')) path += "/";
            return path;
        }
    }
}
