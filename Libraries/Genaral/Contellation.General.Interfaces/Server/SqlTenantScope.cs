// Thêm mới: Phạm vi công ty của request hiện tại (công ty đang làm việc + danh sách công ty được đọc/ghi), để bộ sinh truy vấn tự lọc đa công ty kể cả khi DAL cũ không truyền AllowedCompanyIds.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Phạm vi dữ liệu đa công ty gắn với một request đã xác thực.
    /// </summary>
    public sealed class SqlTenantScope
    {
        /// <summary>Khởi tạo phạm vi; danh sách rỗng nghĩa là chặn toàn bộ dữ liệu (fail-closed).</summary>
        public SqlTenantScope(string activeCompanyId, IReadOnlyCollection<string> readCompanyIds, IReadOnlyCollection<string> writeCompanyIds)
        {
            ActiveCompanyId = activeCompanyId ?? string.Empty;
            ReadCompanyIds = readCompanyIds ?? Array.Empty<string>();
            WriteCompanyIds = writeCompanyIds ?? Array.Empty<string>();
        }

        /// <summary>Công ty đang làm việc (claim cmp); mọi thao tác ghi đều thuộc công ty này.</summary>
        public string ActiveCompanyId { get; }

        /// <summary>Các công ty được phép đọc trong request này (luôn nằm trong claim cmps).</summary>
        public IReadOnlyCollection<string> ReadCompanyIds { get; }

        /// <summary>Các công ty được phép ghi/sửa/xóa trong request này (mặc định chỉ công ty đang làm việc).</summary>
        public IReadOnlyCollection<string> WriteCompanyIds { get; }
    }
}
