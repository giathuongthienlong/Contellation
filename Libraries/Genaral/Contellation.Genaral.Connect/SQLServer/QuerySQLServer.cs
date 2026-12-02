using System.Reflection;
using System.Text;

namespace Contellation.Genaral.Connect.SQLServer
{
    public static class QuerySQLServer
    {
        public static string BuildSelect<T>(
            T? _whereEntity = default,
            string? _tableName = null,
            IEnumerable<string>? _columns = null,
            int? _top = null,
            string? _joins = null,           // ví dụ: "INNER JOIN [OtherTable] ot ON ot.Id = t.Id"
            string? _orderBy = null,         // ví dụ: "[UpdateTime] DESC, [CO_DACode] ASC"
            int? _pageNumber = null,         // Trang bắt đầu từ 1
            int? _pageSize = null            // Số dòng mỗi trang
            )
        {
            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            string selectPart = (_columns != null && _columns.Any())
                ? string.Join(", ", _columns.Select(c => c.StartsWith("[") ? c : $"[{c}]"))
                : "*";

            var sb = new StringBuilder();
            sb.Append("SELECT ");

            // TOP chỉ dùng khi không phân trang
            if (_top.HasValue && _top.Value > 0 && !_pageNumber.HasValue)
                sb.Append($"TOP ({_top.Value}) ");

            sb.Append(selectPart);
            sb.Append($" FROM [{_tableName}]");

            if (!string.IsNullOrWhiteSpace(_joins))
            {
                sb.Append(" ");
                sb.Append(_joins.Trim());
            }

            if (_whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(_whereEntity, properties);
                if (whereClauses.Count > 0)
                {
                    sb.Append(" WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            // ORDER BY bắt buộc khi dùng phân trang
            bool usePaging = _pageNumber.HasValue && _pageSize.HasValue && _pageNumber > 0 && _pageSize > 0;

            if (usePaging)
            {
                if (string.IsNullOrWhiteSpace(_orderBy))
                    throw new ArgumentException("Khi dùng phân trang bắt buộc phải có orderBy.");

                sb.Append(" ORDER BY ");
                sb.Append(_orderBy.Trim());

                int offset = (_pageNumber.Value - 1) * _pageSize.Value;
                sb.Append($" OFFSET {offset} ROWS FETCH NEXT {_pageSize.Value} ROWS ONLY");
            }
            else if (!string.IsNullOrWhiteSpace(_orderBy))
            {
                sb.Append(" ORDER BY ");
                sb.Append(_orderBy.Trim());
            }

            return sb.ToString();
        }

        public static string BuildInsert<T>(
            T _entity,
            string? _tableName = null,
            string? _outputClause = null     // ví dụ: "OUTPUT INSERTED.Id, INSERTED.CO_DACode"
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var columns = new List<string>();
            var values = new List<string>();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);
                if (IsNullOrEmpty(value)) continue;

                columns.Add($"[{prop.Name}]");
                values.Add(FormatValue(value));
            }

            if (columns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO [{_tableName}] ({string.Join(", ", columns)})");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"VALUES ({string.Join(", ", values)})");

            return sb.ToString();
        }

        public static string BuildInsertSelect<T>(
            T _entity,
            string _sourceTable,
            T? _whereEntity = default,
            string? _tableName = null,
            IEnumerable<string>? _selectColumns = null,
            string? _outputClause = null
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));
            if (string.IsNullOrWhiteSpace(_sourceTable))
                throw new ArgumentException($"{nameof(_sourceTable)} không được để trống.");

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var targetColumns = properties.Where(p => !IsNullOrEmpty(p.GetValue(_entity)))
                .Select(p => $"[{p.Name}]").ToList();

            if (targetColumns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            string selectPart = (_selectColumns != null && _selectColumns.Any())
                ? string.Join(", ", _selectColumns)
                : string.Join(", ", targetColumns);

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO [{_tableName}] ({string.Join(", ", targetColumns)})");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"SELECT {selectPart}");
            sb.AppendLine();
            sb.Append($"FROM [{_sourceTable}]");

            if (_whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(_whereEntity, properties);
                if (whereClauses.Count > 0)
                {
                    sb.AppendLine();
                    sb.Append("WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            return sb.ToString();
        }

        public static string BuildUpdate<T>(
            T _entity,
            string? _primaryKey = null,
            string? _tableName = null,
            string? _outputClause = null
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            _primaryKey ??= properties.FirstOrDefault()?.Name
                           ?? throw new InvalidOperationException("Không tìm thấy property nào.");

            var setClauses = new List<string>();
            object? pkValue = null;

            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);

                if (prop.Name.Equals(_primaryKey, StringComparison.OrdinalIgnoreCase))
                {
                    pkValue = value;
                    continue;
                }

                if (IsNullOrEmpty(value)) continue;

                setClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            if (IsNullOrEmpty(pkValue))
                throw new InvalidOperationException($"Giá trị khóa chính '{_primaryKey}' bị null hoặc rỗng.");

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE [{_tableName}] SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE [{_primaryKey}] = {FormatValue(pkValue)}");

            return sb.ToString();
        }

        public static string BuildUpdate<T>(
            T _entity,
            T _whereEntity,
            string? _tableName = null,
            string? _outputClause = null)
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));
            if (_whereEntity == null) throw new ArgumentNullException(nameof(_whereEntity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var setClauses = new List<string>();
            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);
                if (IsNullOrEmpty(value)) continue;

                setClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var whereClauses = BuildWhereClauses(_whereEntity, properties);
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE [{_tableName}] SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE {string.Join(" AND ", whereClauses)}");

            return sb.ToString();
        }

        public static string BuildDelete<T>(
            T entity,
            string? primaryKey = null,
            string? tableName = null,
            string? outputClause = null
            )
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            primaryKey ??= properties.FirstOrDefault()?.Name
                           ?? throw new InvalidOperationException("Không tìm thấy property nào.");

            var pkProp = properties.FirstOrDefault(p =>
                p.Name.Equals(primaryKey, StringComparison.OrdinalIgnoreCase));

            if (pkProp == null)
                throw new ArgumentException($"Không tìm thấy property khóa chính '{primaryKey}'.");

            var pkValue = pkProp.GetValue(entity);
            if (IsNullOrEmpty(pkValue))
                throw new InvalidOperationException($"Giá trị khóa chính '{primaryKey}' bị null hoặc rỗng.");

            var sb = new StringBuilder();
            sb.Append($"DELETE FROM [{tableName}]");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.Append($" WHERE [{primaryKey}] = {FormatValue(pkValue)}");

            return sb.ToString();
        }

        public static string BuildDeleteByCondition<T>(
            T _whereEntity,
            string? _tableName = null,
            string? _outputClause = null
            )
        {
            if (_whereEntity == null) throw new ArgumentNullException(nameof(_whereEntity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var whereClauses = BuildWhereClauses(_whereEntity, properties);
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào (tránh xóa toàn bộ bảng).");

            var sb = new StringBuilder();
            sb.Append($"DELETE FROM [{_tableName}]");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE {string.Join(" AND ", whereClauses)}");

            return sb.ToString();
        }

        public static string BuildExecute(
            string _spName,
            object? _parameters = null
            )
        {
            if (string.IsNullOrWhiteSpace(_spName))
                throw new ArgumentException("Tên stored procedure không được để trống.");

            if (_parameters == null) { return $"EXEC {_spName}"; }

            var props = _parameters.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

            var paramList = new List<string>();

            foreach (var prop in props)
            {
                var value = prop.GetValue(_parameters);

                string paramName = prop.Name.StartsWith("@") ? prop.Name : "@" + prop.Name;

                // null hoặc string.Empty → NULL
                if (IsNullOrEmpty(value))
                {
                    paramList.Add($"{paramName} = NULL");
                }
                else
                {
                    paramList.Add($"{paramName} = {FormatValue(value)}");
                }
            }

            if (paramList.Count == 0)
                return $"EXEC {_spName}";

            return $"EXEC {_spName} {string.Join(", ", paramList)}";
        }

        // ==================== Helper ====================

        private static List<string> BuildWhereClauses<T>(
            T _whereEntity,
            PropertyInfo[] _properties
            )
        {
            var whereClauses = new List<string>();

            foreach (var prop in _properties)
            {
                var value = prop.GetValue(_whereEntity);
                if (IsNullOrEmpty(value)) continue;

                whereClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            return whereClauses;
        }

        public static string GetTableName(Type _type, string _name = "In_")
        {
            var name = _type.Name;
            if (name.StartsWith($"{_name}", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(3);
            return name;
        }

        private static PropertyInfo[] GetWritableProperties(Type _type)
        {
            return _type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                       .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
                       .ToArray();
        }

        private static bool IsNullOrEmpty(object _value)
        {
            if (_value == null) return true;
            if (_value is string s && string.IsNullOrEmpty(s)) return true;
            return false;
        }

        private static string FormatValue(object _value)
        {
            switch (_value)
            {
                case string s:
                    return $"N'{Escape(s)}'";

                case DateTime dt:
                    return $"'{dt:yyyy-MM-dd HH:mm:ss}'";

                case DateTimeOffset dto:
                    return $"'{dto:yyyy-MM-dd HH:mm:ss}'";

                case bool b:
                    return b ? "1" : "0";

                case Enum e:
                    return Convert.ToInt32(e).ToString();

                default:
                    return _value.ToString().Replace(',', '.');
            }
        }

        private static string Escape(string value)
        {
            return value?.Replace("'", "''") ?? "";
        }
    }
}
