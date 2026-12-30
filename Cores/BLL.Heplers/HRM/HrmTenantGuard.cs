// Thay đổi: Trả lỗi 403 rõ ràng khi công ty mẹ cố gắng thêm/sửa/xóa/duyệt dữ liệu thuộc công ty con (vốn nằm trong phạm vi đọc nhưng ngoài phạm vi ghi).
using BLL.Exceptions;
using Contellation.General.Interfaces.Server;

namespace BLL.Heplers
{
    /// <summary>
    /// Các kiểm tra phạm vi công ty dùng chung cho tầng BLL.
    /// </summary>
    public static class HrmTenantGuard
    {
        /// <summary>Thông báo chuẩn khi công ty mẹ thao tác ghi trên dữ liệu công ty con.</summary>
        public const string SubsidiaryWriteForbiddenMessage = "Công ty mẹ chỉ được xem dữ liệu của công ty con, không được phép thêm, sửa hoặc xóa.";

        /// <summary>
        /// Kiểm tra quyền ghi trên bản ghi: ném 403 nếu bản ghi thuộc công ty con (được đọc nhưng không được ghi),
        /// hoặc 404 nếu ngoài phạm vi truy cập.
        /// </summary>
        public static void EnsureWritable(string? companyId, string notFoundMessage, string errorCode = "NOT_FOUND_OR_FORBIDDEN")
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return;
            string normalized = companyId?.Trim() ?? string.Empty;
            if (normalized.Length > 0 && scope.WriteCompanyIds.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                return;

            // Sửa: Nếu thuộc phạm vi đọc (công ty con của công ty mẹ) nhưng không thuộc phạm vi ghi -> trả 403 thay vì 404.
            if (normalized.Length > 0 && scope.ReadCompanyIds.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                throw new HrmBusinessException(SubsidiaryWriteForbiddenMessage, 403, "FORBIDDEN_SUBSIDIARY_WRITE");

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
