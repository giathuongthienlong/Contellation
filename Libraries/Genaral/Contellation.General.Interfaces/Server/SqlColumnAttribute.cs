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

        public SqlColumnAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên cột SQL không được để trống.", nameof(name));
            Name = name.Trim();
        }
    }
}
