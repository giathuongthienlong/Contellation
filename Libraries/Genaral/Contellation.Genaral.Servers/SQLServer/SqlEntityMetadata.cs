// Thêm mới: Metadata đã cache của lớp/interface thực thể để sinh T-SQL an toàn (chỉ cho phép định danh từ metadata whitelist).
using System.Text.RegularExpressions;

namespace Contellation.Genaral.Servers.SQLServer
{
    /// <summary>
    /// Chứa toàn bộ thông tin bảng, view, khóa chính, cột đa công ty và danh sách cột whitelist của một kiểu thực thể.
    /// </summary>
    public sealed class SqlEntityMetadata
    {
        private static readonly Regex _safeIdentifierRegex = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

        public Type EntityType { get; }
        public string Schema { get; }
        public string TableName { get; }
        public string EscapedTable { get; }
        public string? ViewSchema { get; }
        public string? ViewName { get; }
        public string? EscapedView { get; }
        public IReadOnlyList<SqlColumnMetadata> AllColumns { get; }
        public IReadOnlyList<SqlColumnMetadata> InsertableColumns { get; }
        public IReadOnlyList<SqlColumnMetadata> UpdatableColumns { get; }
        public SqlColumnMetadata? KeyColumn { get; }
        public SqlColumnMetadata? TenantColumn { get; }
        public SqlColumnMetadata? SoftDeleteColumn { get; }
        public SqlColumnMetadata? UpdateTimeColumn { get; }
        public SqlColumnMetadata? UpdateByColumn { get; }
        private readonly Dictionary<string, SqlColumnMetadata> _lookupByName;

        public SqlEntityMetadata(
            Type entityType,
            string schema,
            string tableName,
            string? viewSchema,
            string? viewName,
            IReadOnlyList<SqlColumnMetadata> allColumns)
        {
            EntityType = entityType;
            Schema = schema;
            TableName = tableName;
            EscapedTable = $"{EscapePart(schema)}.{EscapePart(tableName)}";
            ViewSchema = viewSchema;
            ViewName = viewName;
            EscapedView = string.IsNullOrWhiteSpace(viewName)
                ? null
                : $"{EscapePart(string.IsNullOrWhiteSpace(viewSchema) ? schema : viewSchema)}.{EscapePart(viewName)}";

            AllColumns = allColumns;
            KeyColumn = allColumns.FirstOrDefault(c => c.IsKey)
                        ?? allColumns.FirstOrDefault(c => string.Equals(c.ColumnName, "Id", StringComparison.OrdinalIgnoreCase));
            TenantColumn = allColumns.FirstOrDefault(c => c.IsTenantColumn)
                           ?? allColumns.FirstOrDefault(c => string.Equals(c.ColumnName, "CompanyId", StringComparison.OrdinalIgnoreCase));
            SoftDeleteColumn = allColumns.FirstOrDefault(c => c.IsSoftDeleteColumn)
                               ?? allColumns.FirstOrDefault(c => string.Equals(c.ColumnName, "IsDeleted", StringComparison.OrdinalIgnoreCase));
            UpdateTimeColumn = allColumns.FirstOrDefault(c => string.Equals(c.ColumnName, "UpdateTime", StringComparison.OrdinalIgnoreCase));
            UpdateByColumn = allColumns.FirstOrDefault(c => string.Equals(c.ColumnName, "UpdateBy", StringComparison.OrdinalIgnoreCase));

            InsertableColumns = allColumns.Where(c => !c.IsIdentity && !c.IsReadOnly).ToArray();
            UpdatableColumns = allColumns.Where(c => !c.IsKey && !c.IsIdentity && !c.IsReadOnly
                && !string.Equals(c.ColumnName, "CreateTime", StringComparison.OrdinalIgnoreCase)).ToArray();

            _lookupByName = new Dictionary<string, SqlColumnMetadata>(StringComparer.OrdinalIgnoreCase);
            foreach (SqlColumnMetadata col in allColumns)
            {
                _lookupByName.TryAdd(col.PropertyName, col);
                _lookupByName.TryAdd(col.ColumnName, col);
            }
        }

        /// <summary>
        /// Tra cứu cột theo tên thuộc tính hoặc tên cột SQL trong whitelist; ném lỗi nếu tên không hợp lệ để chống SQL Injection.
        /// </summary>
        public SqlColumnMetadata ResolveColumn(string propertyOrColumnName)
        {
            if (string.IsNullOrWhiteSpace(propertyOrColumnName) || !_lookupByName.TryGetValue(propertyOrColumnName.Trim(), out SqlColumnMetadata? col))
                throw new InvalidOperationException($"Cột '{propertyOrColumnName}' không tồn tại trong metadata whitelist của '{EntityType.Name}'.");
            return col;
        }

        /// <summary>Kiểm tra và bọc một phần định danh SQL bằng dấu ngoặc vuông an toàn.</summary>
        public static string EscapePart(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                throw new ArgumentException("Định danh SQL không được để trống.", nameof(identifier));

            string clean = identifier.Trim().Trim('[', ']');
            if (!_safeIdentifierRegex.IsMatch(clean))
                throw new InvalidOperationException($"Định danh SQL '{identifier}' chứa ký tự không hợp lệ.");

            return $"[{clean}]";
        }
    }
}
