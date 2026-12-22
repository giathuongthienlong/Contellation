// Thêm mới: Bộ sinh câu lệnh SQL tham số hóa (SqlParameterizedQuery) bổ sung cho QuerySQLServer,
// giúp tạo SELECT / INSERT / UPDATE / DELETE từ entity mà không ghép giá trị trực tiếp vào chuỗi SQL (chống SQL Injection 100%).
using Contellation.Genaral.Servers.Tds;
using System.Reflection;

namespace Contellation.Genaral.Servers
{
    /// <summary>
    /// Kết quả sinh câu lệnh SQL có tham số: gồm chuỗi câu lệnh chứa placeholder <c>@p0, @p1, ...</c>
    /// và danh sách <see cref="SqlServerParameter"/> tương ứng để truyền thẳng vào <c>SqlExecute</c>.
    /// </summary>
    public sealed class SqlParameterizedQuery
    {
        /// <summary>Câu lệnh SQL đã gắn tham số.</summary>
        public string Sql { get; }

        /// <summary>Danh sách tham số tương ứng với các placeholder trong <see cref="Sql"/>.</summary>
        public IReadOnlyList<SqlServerParameter> Parameters { get; }

        public SqlParameterizedQuery(string sql, IReadOnlyList<SqlServerParameter> parameters)
        {
            Sql = sql;
            Parameters = parameters;
        }
    }

    /// <summary>
    /// Sinh câu lệnh SQL Server dạng tham số hóa từ entity (an toàn tuyệt đối với dữ liệu người dùng nhập).
    /// </summary>
    public static class QuerySQLServerParameterized
    {
        /// <summary>
        /// Sinh câu lệnh <c>SELECT</c> kèm mệnh đề <c>WHERE</c> tham số hóa từ các property khác null/rỗng của <paramref name="filter"/>.
        /// </summary>
        public static SqlParameterizedQuery BuildSelect<T>(T? filter, string? tableName = null)
        {
            string table = EscapeIdentifier(string.IsNullOrWhiteSpace(tableName) ? QuerySQLServer.GetTableName(typeof(T)) : tableName);
            var parameters = new List<SqlServerParameter>();
            var conditions = new List<string>();

            if (filter is not null)
            {
                int idx = 0;
                foreach (PropertyInfo prop in GetUsableProperties(typeof(T)))
                {
                    object? val = prop.GetValue(filter);
                    if (IsSkippedValue(val)) continue;
                    string pName = $"@p{idx++}";
                    conditions.Add($"{EscapeIdentifier(prop.Name)} = {pName}");
                    parameters.Add(new SqlServerParameter(pName, val));
                }
            }

            string sql = conditions.Count == 0
                ? $"SELECT * FROM {table}"
                : $"SELECT * FROM {table} WHERE {string.Join(" AND ", conditions)}";

            return new SqlParameterizedQuery(sql, parameters);
        }

        /// <summary>
        /// Sinh câu lệnh <c>INSERT</c> tham số hóa từ các property khác null/rỗng của <paramref name="entity"/>.
        /// </summary>
        public static SqlParameterizedQuery BuildInsert<T>(T entity, string? tableName = null)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));

            string table = EscapeIdentifier(string.IsNullOrWhiteSpace(tableName) ? QuerySQLServer.GetTableName(typeof(T)) : tableName);
            var cols = new List<string>();
            var valNames = new List<string>();
            var parameters = new List<SqlServerParameter>();

            int idx = 0;
            foreach (PropertyInfo prop in GetUsableProperties(typeof(T)))
            {
                object? val = prop.GetValue(entity);
                if (IsSkippedValue(val)) continue;
                string pName = $"@p{idx++}";
                cols.Add(EscapeIdentifier(prop.Name));
                valNames.Add(pName);
                parameters.Add(new SqlServerParameter(pName, val));
            }

            if (cols.Count == 0)
                throw new InvalidOperationException("Không có cột nào có giá trị để sinh câu lệnh INSERT.");

            string sql = $"INSERT INTO {table} ({string.Join(", ", cols)}) VALUES ({string.Join(", ", valNames)})";
            return new SqlParameterizedQuery(sql, parameters);
        }

        /// <summary>
        /// Sinh câu lệnh <c>UPDATE</c> tham số hóa theo tên cột khóa chính <paramref name="keyColumn"/> (mặc định là property đầu tiên).
        /// </summary>
        public static SqlParameterizedQuery BuildUpdate<T>(T entity, string? keyColumn = null, string? tableName = null)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));

            PropertyInfo[] props = GetUsableProperties(typeof(T));
            if (props.Length == 0)
                throw new InvalidOperationException($"Kiểu '{typeof(T).Name}' không có property hợp lệ.");

            string keyName = string.IsNullOrWhiteSpace(keyColumn) ? props[0].Name : keyColumn.Trim();
            PropertyInfo? keyProp = props.FirstOrDefault(p => p.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"Không tìm thấy cột khóa '{keyName}' trên kiểu '{typeof(T).Name}'.", nameof(keyColumn));

            object? keyVal = keyProp.GetValue(entity);
            if (IsSkippedValue(keyVal))
                throw new InvalidOperationException($"Giá trị cột khóa '{keyName}' không được null hoặc rỗng khi UPDATE.");

            string table = EscapeIdentifier(string.IsNullOrWhiteSpace(tableName) ? QuerySQLServer.GetTableName(typeof(T)) : tableName);
            var setClauses = new List<string>();
            var parameters = new List<SqlServerParameter>();

            int idx = 0;
            foreach (PropertyInfo prop in props)
            {
                if (prop.Name.Equals(keyProp.Name, StringComparison.OrdinalIgnoreCase)) continue;
                object? val = prop.GetValue(entity);
                if (IsSkippedValue(val)) continue;
                string pName = $"@p{idx++}";
                setClauses.Add($"{EscapeIdentifier(prop.Name)} = {pName}");
                parameters.Add(new SqlServerParameter(pName, val));
            }

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào cần cập nhật trong câu lệnh UPDATE.");

            parameters.Add(new SqlServerParameter("@key", keyVal));
            string sql = $"UPDATE {table} SET {string.Join(", ", setClauses)} WHERE {EscapeIdentifier(keyProp.Name)} = @key";
            return new SqlParameterizedQuery(sql, parameters);
        }

        /// <summary>
        /// Sinh câu lệnh <c>DELETE</c> tham số hóa theo giá trị khóa chính.
        /// </summary>
        public static SqlParameterizedQuery BuildDelete<T>(object keyValue, string? keyColumn = null, string? tableName = null)
        {
            if (IsSkippedValue(keyValue))
                throw new ArgumentException("Giá trị khóa chính không được null hoặc rỗng khi DELETE.", nameof(keyValue));

            PropertyInfo[] props = GetUsableProperties(typeof(T));
            string keyName = string.IsNullOrWhiteSpace(keyColumn)
                ? (props.FirstOrDefault()?.Name ?? throw new InvalidOperationException($"Kiểu '{typeof(T).Name}' không có property hợp lệ."))
                : keyColumn.Trim();

            string table = EscapeIdentifier(string.IsNullOrWhiteSpace(tableName) ? QuerySQLServer.GetTableName(typeof(T)) : tableName);
            string sql = $"DELETE FROM {table} WHERE {EscapeIdentifier(keyName)} = @key";
            return new SqlParameterizedQuery(sql, new[] { new SqlServerParameter("@key", keyValue) });
        }

        private static PropertyInfo[] GetUsableProperties(Type type) =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
                .ToArray();

        private static bool IsSkippedValue(object? val) =>
            val is null || val == DBNull.Value || (val is string s && string.IsNullOrEmpty(s));

        private static string EscapeIdentifier(string id) =>
            string.Join(".", id.Split('.').Select(p => $"[{p.Trim().Trim('[', ']').Replace("]", "]]")}]"));
    }
}
