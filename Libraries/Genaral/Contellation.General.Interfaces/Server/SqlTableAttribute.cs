// Thêm mới: Khai báo tên bảng và schema SQL Server cho lớp hoặc interface để bộ sinh truy vấn tự động tạo câu lệnh SELECT/INSERT/UPDATE/DELETE.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Gắn lên lớp hoặc interface đại diện thực thể SQL Server để tự sinh câu lệnh truy vấn tham số hóa.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = true, AllowMultiple = false)]
    public sealed class SqlTableAttribute : Attribute
    {
        /// <summary>Tên bảng đích trong SQL Server (không chứa dấu ngoặc vuông).</summary>
        public string Name { get; }

        /// <summary>Tên schema (mặc định là <c>dbo</c>).</summary>
        public string Schema { get; set; } = "dbo";

        /// <summary>Tên View đọc dữ liệu đi kèm (tùy chọn, dùng khi gọi truy vấn ở chế độ UseView).</summary>
        public string? ViewName { get; set; }

        public SqlTableAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên bảng SQL không được để trống.", nameof(name));
            Name = name.Trim();
        }
    }
}
