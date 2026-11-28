using Contellation.General.Interfaces.Server;
using System.Reflection;
using System.Text;

namespace Contellation.Genaral.Connect.SQLServer
{
    public static class QuerySQLServer
    {
        /// <summary>
        /// SELECT hỗ trợ TOP, JOIN, ORDER BY, WHERE, Phân trang (OFFSET/FETCH)
        /// </summary>
        public static string BuildSelect<T>(
            T? whereEntity = default,
            string? tableName = null,
            IEnumerable<string>? columns = null,
            int? top = null,
            string? joins = null,           // ví dụ: "INNER JOIN [OtherTable] ot ON ot.Id = t.Id"
            string? orderBy = null,         // ví dụ: "[UpdateTime] DESC, [CO_DACode] ASC"
            int? pageNumber = null,         // Trang bắt đầu từ 1
            int? pageSize = null            // Số dòng mỗi trang
            )
        {
            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            string selectPart = (columns != null && columns.Any())
                ? string.Join(", ", columns.Select(c => c.StartsWith("[") ? c : $"[{c}]"))
                : "*";

            var sb = new StringBuilder();
            sb.Append("SELECT ");

            // TOP chỉ dùng khi không phân trang
            if (top.HasValue && top.Value > 0 && !pageNumber.HasValue)
                sb.Append($"TOP ({top.Value}) ");

            sb.Append(selectPart);
            sb.Append($" FROM [{tableName}]");

            if (!string.IsNullOrWhiteSpace(joins))
            {
                sb.Append(" ");
                sb.Append(joins.Trim());
            }

            if (whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(whereEntity, properties);
                if (whereClauses.Count > 0)
                {
                    sb.Append(" WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            // ORDER BY bắt buộc khi dùng phân trang
            bool usePaging = pageNumber.HasValue && pageSize.HasValue && pageNumber > 0 && pageSize > 0;

            if (usePaging)
            {
                if (string.IsNullOrWhiteSpace(orderBy))
                    throw new ArgumentException("Khi dùng phân trang bắt buộc phải có orderBy.");

                sb.Append(" ORDER BY ");
                sb.Append(orderBy.Trim());

                int offset = (pageNumber.Value - 1) * pageSize.Value;
                sb.Append($" OFFSET {offset} ROWS FETCH NEXT {pageSize.Value} ROWS ONLY");
            }
            else if (!string.IsNullOrWhiteSpace(orderBy))
            {
                sb.Append(" ORDER BY ");
                sb.Append(orderBy.Trim());
            }

            return sb.ToString();
        }

        public static string BuildInsert<T>(
            T entity,
            string? tableName = null,
            string? outputClause = null     // ví dụ: "OUTPUT INSERTED.Id, INSERTED.CO_DACode"
            )
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var columns = new List<string>();
            var values = new List<string>();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(entity);
                if (IsNullOrEmpty(value)) continue;

                columns.Add($"[{prop.Name}]");
                values.Add(FormatValue(value));
            }

            if (columns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO [{tableName}] ({string.Join(", ", columns)})");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"VALUES ({string.Join(", ", values)})");

            return sb.ToString();
        }

        public static string BuildInsertSelect<T>(
            T entity,
            string sourceTable,
            T? whereEntity = default,
            string? tableName = null,
            IEnumerable<string>? selectColumns = null,
            string? outputClause = null
            )
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (string.IsNullOrWhiteSpace(sourceTable))
                throw new ArgumentException($"{nameof(sourceTable)} không được để trống.");

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var targetColumns = properties.Where(p => !IsNullOrEmpty(p.GetValue(entity)))
                .Select(p => $"[{p.Name}]").ToList();

            if (targetColumns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            string selectPart = (selectColumns != null && selectColumns.Any())
                ? string.Join(", ", selectColumns)
                : string.Join(", ", targetColumns);

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO [{tableName}] ({string.Join(", ", targetColumns)})");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"SELECT {selectPart}");
            sb.AppendLine();
            sb.Append($"FROM [{sourceTable}]");

            if (whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(whereEntity, properties);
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

            var setClauses = new List<string>();
            object? pkValue = null;

            foreach (var prop in properties)
            {
                var value = prop.GetValue(entity);

                if (prop.Name.Equals(primaryKey, StringComparison.OrdinalIgnoreCase))
                {
                    pkValue = value;
                    continue;
                }

                if (IsNullOrEmpty(value)) continue;

                setClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            if (IsNullOrEmpty(pkValue))
                throw new InvalidOperationException($"Giá trị khóa chính '{primaryKey}' bị null hoặc rỗng.");

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE [{tableName}] SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.Append($" WHERE [{primaryKey}] = {FormatValue(pkValue)}");

            return sb.ToString();
        }

        public static string BuildUpdate<T>(
            T entity,
            T whereEntity,
            string? tableName = null,
            string? outputClause = null)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (whereEntity == null) throw new ArgumentNullException(nameof(whereEntity));

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var setClauses = new List<string>();
            foreach (var prop in properties)
            {
                var value = prop.GetValue(entity);
                if (IsNullOrEmpty(value)) continue;

                setClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var whereClauses = BuildWhereClauses(whereEntity, properties);
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE [{tableName}] SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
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

        // =====================================================
        // 7. DELETE với WHERE tự động từ object (+ OUTPUT)
        // =====================================================
        /// <summary>
        /// 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="whereEntity"></param>
        /// <param name="tableName"></param>
        /// <param name="outputClause"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        public static string BuildDeleteByCondition<T>(
            T whereEntity,
            string? tableName = null,
            string? outputClause = null
            )
        {
            if (whereEntity == null) throw new ArgumentNullException(nameof(whereEntity));

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var whereClauses = BuildWhereClauses(whereEntity, properties);
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào (tránh xóa toàn bộ bảng).");

            var sb = new StringBuilder();
            sb.Append($"DELETE FROM [{tableName}]");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.Append($" WHERE {string.Join(" AND ", whereClauses)}");

            return sb.ToString();
        }

        // =====================================================
        // 8. EXECUTE Stored Procedure
        // null / string.Empty → NULL
        // =====================================================
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_spName"></param>
        /// <param name="_parameters"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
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
            T whereEntity, 
            PropertyInfo[] properties
            )
        {
            var whereClauses = new List<string>();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(whereEntity);
                if (IsNullOrEmpty(value)) continue;

                whereClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            return whereClauses;
        }

        private static string GetTableName(Type type)
        {
            var name = type.Name;
            if (name.StartsWith("En_", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(3);
            return name;
        }

        private static PropertyInfo[] GetWritableProperties(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                       .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
                       .ToArray();
        }

        private static bool IsNullOrEmpty(object value)
        {
            if (value == null) return true;
            if (value is string s && string.IsNullOrEmpty(s)) return true;
            return false;
        }

        private static string FormatValue(object value)
        {
            switch (value)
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
                    return value.ToString().Replace(',', '.');
            }
        }

        private static string Escape(string value)
        {
            return value?.Replace("'", "''") ?? "";
        }
    }
}
