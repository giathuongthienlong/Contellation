// Thêm mới: Kiểm tra bản ghi cha (nhân viên, nhiệm vụ, hội thoại) có thuộc công ty được phép ghi của request hay không, dùng cho các bảng con không có cột CompanyId.
using BLL.Exceptions;
using Contellation.General.Interfaces.Server;

namespace BLL.Heplers
{
    /// <summary>
    /// Các kiểm tra phạm vi công ty dùng chung cho tầng BLL.
    /// </summary>
    public static class HrmTenantGuard
    {
        /// <summary>Ném lỗi 404 nếu CompanyId không thuộc phạm vi ghi của request (chỉ công ty đang làm việc).</summary>
        public static void EnsureWritable(string? companyId, string notFoundMessage, string errorCode = "NOT_FOUND_OR_FORBIDDEN")
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return;
            if (string.IsNullOrWhiteSpace(companyId) || !scope.WriteCompanyIds.Contains(companyId.Trim(), StringComparer.OrdinalIgnoreCase))
                throw new HrmBusinessException(notFoundMessage, 404, errorCode);
        }

        /// <summary>Ném lỗi 404 nếu CompanyId không thuộc phạm vi đọc của request.</summary>
        public static void EnsureReadable(string? companyId, string notFoundMessage, string errorCode = "NOT_FOUND_OR_FORBIDDEN")
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return;
            if (string.IsNullOrWhiteSpace(companyId) || !scope.ReadCompanyIds.Contains(companyId.Trim(), StringComparer.OrdinalIgnoreCase))
                throw new HrmBusinessException(notFoundMessage, 404, errorCode);
        }

        /// <summary>Danh sách CompanyId được ghi, nối bằng dấu phẩy để truyền cho Stored Procedure; null khi không chạy trong request API.</summary>
        public static string? CurrentWriteCompanyIdsCsv()
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            return scope is null ? null : string.Join(",", scope.WriteCompanyIds);
        }
    }
}
