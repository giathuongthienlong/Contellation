// Thêm mới: Bộ lọc có cấu trúc truyền cho bộ sinh truy vấn tự động (phân trang, tìm kiếm, sắp xếp, lọc đa công ty, chọn View).
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Mô tả điều kiện lọc, sắp xếp, phân trang và phạm vi đa công ty cho truy vấn tự sinh.
    /// Toàn bộ tên cột được kiểm tra theo whitelist metadata của lớp/interface để chặn SQL Injection.
    /// </summary>
    public sealed class SqlQueryFilter
    {
        /// <summary>Điều kiện bằng (cột = @p), khóa là tên thuộc tính hoặc tên cột trong whitelist.</summary>
        public Dictionary<string, object?> Equals { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Điều kiện chứa chuỗi (LIKE N'%' + @p + N'%'), khóa là tên thuộc tính hoặc tên cột trong whitelist.</summary>
        public Dictionary<string, string> Contains { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Điều kiện lớn hơn hoặc bằng (>= @p) — hữu ích cho lọc từ ngày.</summary>
        public Dictionary<string, object> GreaterThanOrEqual { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Điều kiện nhỏ hơn hoặc bằng (&lt;= @p) — hữu ích cho lọc đến ngày.</summary>
        public Dictionary<string, object> LessThanOrEqual { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Từ khóa tìm kiếm áp dụng (OR LIKE) trên danh sách cột trong <see cref="SearchColumns"/>.</summary>
        public string? SearchKeyword { get; set; }

        /// <summary>Danh sách tên thuộc tính/cột áp dụng tìm kiếm <see cref="SearchKeyword"/>.</summary>
        public List<string> SearchColumns { get; set; } = new();

        /// <summary>Danh sách CompanyId mà người dùng được phép xem; tự động lọc nếu thực thể có cột CompanyId.</summary>
        public IReadOnlyCollection<string>? AllowedCompanyIds { get; set; }

        /// <summary>Bỏ qua điều kiện IsDeleted = 0 khi đặt bằng true (mặc định false).</summary>
        public bool IncludeDeleted { get; set; }

        /// <summary>Nếu thực thể có gắn ViewName hoặc [SqlView], ưu tiên đọc từ View thay vì bảng gốc.</summary>
        public bool UseView { get; set; }

        /// <summary>Tên thuộc tính hoặc tên cột sắp xếp (phải thuộc whitelist của thực thể).</summary>
        public string? OrderBy { get; set; }

        /// <summary>Sắp xếp giảm dần (DESC) nếu true, tăng dần (ASC) nếu false.</summary>
        public bool OrderDescending { get; set; }

        /// <summary>Số trang (bắt đầu từ 1). Nếu &lt;= 0 hoặc PageSize &lt;= 0 thì không phân trang.</summary>
        public int PageIndex { get; set; }

        /// <summary>Số bản ghi mỗi trang (giới hạn an toàn tối đa 500).</summary>
        public int PageSize { get; set; }
    }
}
