// Thêm mới: Khai báo tên View SQL Server dùng cho các truy vấn đọc tổng hợp từ nhiều bảng.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Gắn lên lớp hoặc interface đọc dữ liệu từ một SQL View (chỉ đọc).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = true, AllowMultiple = false)]
    public sealed class SqlViewAttribute : Attribute
    {
        /// <summary>Tên View trong SQL Server.</summary>
        public string Name { get; }

        /// <summary>Tên schema (mặc định là <c>dbo</c>).</summary>
        public string Schema { get; set; } = "dbo";

        public SqlViewAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên View SQL không được để trống.", nameof(name));
            Name = name.Trim();
        }
    }
}
