// Thêm mới: Ánh xạ thuộc tính C# sang tên cột SQL Server tương ứng (tự sinh truy vấn & lọc whitelist chống SQL Injection).
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Chỉ định tên cột trong SQL Server cho một thuộc tính của lớp/interface.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlColumnAttribute : Attribute
    {
        /// <summary>Tên cột thực tế trong bảng hoặc View SQL Server.</summary>
        public string Name { get; }

        /// <summary>Đánh dấu cột chỉ đọc (chỉ xuất hiện ở SELECT/View, không đưa vào INSERT/UPDATE).</summary>
        public bool ReadOnly { get; set; }

        /// <summary>Tên cột trên bảng gốc nếu khác với tên cột trong View.</summary>
        // Thêm mới: Cho phép View giữ tên hiển thị trong khi bảng gốc dùng tên cột thực tế.
        public string? TableName { get; set; }

        /// <summary>Cho biết cột chỉ tồn tại trong View; khi đọc bảng gốc sẽ trả về NULL.</summary>
        // Thêm mới: Cho phép đọc bảng gốc để cập nhật thực thể mà không chọn các cột chỉ có trong View.
        public bool ViewOnly { get; set; }

        public SqlColumnAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên cột SQL không được để trống.", nameof(name));
            Name = name.Trim();
        }
    }
}
