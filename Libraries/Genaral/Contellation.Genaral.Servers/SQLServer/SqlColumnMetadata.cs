// Thêm mới: Thông tin ánh xạ một thuộc tính C# với cột SQL Server tương ứng (dùng trong cache metadata bộ sinh truy vấn).
using System.Reflection;

namespace Contellation.Genaral.Servers.SQLServer
{
    /// <summary>
    /// Lưu thông tin phản chiếu (reflection) đã cache của một cột SQL thuộc thực thể.
    /// </summary>
    public sealed class SqlColumnMetadata
    {
        public PropertyInfo Property { get; }
        public string PropertyName { get; }
        public string ColumnName { get; }
        public string EscapedColumnName { get; }
        public bool IsKey { get; }
        public bool IsIdentity { get; }
        public bool IsReadOnly { get; }
        public bool IsTenantColumn { get; }
        public bool IsSoftDeleteColumn { get; }

        public SqlColumnMetadata(
            PropertyInfo property,
            string columnName,
            bool isKey,
            bool isIdentity,
            bool isReadOnly,
            bool isTenantColumn,
            bool isSoftDeleteColumn)
        {
            Property = property;
            PropertyName = property.Name;
            ColumnName = columnName;
            EscapedColumnName = SqlEntityMetadata.EscapePart(columnName);
            IsKey = isKey;
            IsIdentity = isIdentity;
            IsReadOnly = isReadOnly;
            IsTenantColumn = isTenantColumn;
            IsSoftDeleteColumn = isSoftDeleteColumn;
        }
    }
}
