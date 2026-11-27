using Contellation.General.Interfaces.Server;
using System.Reflection;
using System.Text;

namespace Contellation.Genaral.Connect.SQLServer
{
    internal class QuerySQLServer : In_QuerySQLServer
    {
        public string BuildSelect<T>(T? _whereEntity = default, string? _tableName = "",
            IEnumerable<string>? _columns = null)
        {
            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            string selectPart = (_columns != null && _columns.Any())
                ? string.Join(", ", _columns.Select(c => c.StartsWith("[") ? c : $"[{c}]")) : "*";

            var sb = new StringBuilder();
            sb.Append($"SELECT {selectPart} FROM {_tableName}");

            if (_whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(_whereEntity, properties);
                if (whereClauses.Count > 0)
                {
                    sb.Append(" WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            return sb.ToString();
        }

        public string BuildInsert<T>(T _entity, string? _tableName = "")
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var columns = new List<string>();
            var values = new List<string>();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);

                // null hoặc string.Empty → bỏ qua
                if (IsNullOrEmpty(value!)) { continue; }

                columns.Add($"[{prop.Name}]");
                values.Add(FormatValue(value!));
            }

            if (columns.Count == 0) { throw new InvalidOperationException("Không có cột nào để thêm."); }

            return $"INSERT INTO {_tableName} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";
        }

        public string BuildInsertSelect<T>(T _entity, string _sourceTable, T? _whereEntity = default,
            string? _tableName = "", IEnumerable<string>? _selectColumns = null)
        {
            if (_entity == null) { throw new ArgumentNullException(nameof(_entity)); }
            if (string.IsNullOrWhiteSpace(_sourceTable))
            {
                throw new ArgumentException($"{nameof(_sourceTable)} không được để trống.");
            }

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var targetColumns = properties.Where(p => !IsNullOrEmpty(p.GetValue(_entity)))
                .Select(p => $"[{p.Name}]").ToList();

            if (targetColumns.Count == 0) { throw new InvalidOperationException("Không có cột nào để insert."); }

            string selectPart = (_selectColumns != null && _selectColumns.Any())
                ? string.Join(", ", _selectColumns)
                : string.Join(", ", targetColumns);

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO [{_tableName}] ({string.Join(", ", targetColumns)})");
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

        public string BuildUpdate<T>(T _entity, string? _primaryKey = "", string? _tableName = "")
        {
            if (_entity == null) { throw new ArgumentNullException(nameof(_entity)); }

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
                    continue; // không update khóa chính
                }

                // null hoặc string.Empty → bỏ qua
                if (IsNullOrEmpty(value!)) { continue; }

                setClauses.Add($"[{prop.Name}] = {FormatValue(value!)}");
            }

            if (IsNullOrEmpty(pkValue!))
            {
                throw new InvalidOperationException($"Giá trị khóa chính '{_primaryKey}' bị null hoặc rỗng.");
            }

            if (setClauses.Count == 0)
            {
                throw new InvalidOperationException("Không có cột nào để thay đổi.");
            }

            return $"UPDATE {_tableName} SET {string.Join(", ", setClauses)} WHERE [{_primaryKey}] = {FormatValue(pkValue)}";
        }

        public string BuildUpdate<T>(T _entity, T _whereEntity, string? _tableName = "")
        {
            if (_entity == null) { throw new ArgumentNullException(nameof(_entity)); }
            if (_whereEntity == null) { throw new ArgumentNullException(nameof(_whereEntity)); }

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            // SET clauses
            var setClauses = new List<string>();
            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);
                if (IsNullOrEmpty(value!)) { continue; }

                setClauses.Add($"[{prop.Name}] = {FormatValue(value!)}");
            }

            if (setClauses.Count == 0) { throw new InvalidOperationException("Không có cột nào để update."); }

            // WHERE clauses (từ _whereEntity)
            var whereClauses = BuildWhereClauses(_whereEntity, properties);

            if (whereClauses.Count == 0) { throw new InvalidOperationException("Không có điều kiện WHERE nào."); }

            return $"UPDATE [{_tableName}] SET {string.Join(", ", setClauses)} WHERE {string.Join(" AND ", whereClauses)}";
        }

        public string BuildDelete<T>(T _entity, string? _primaryKey = "", string? _tableName = "")
        {
            if (_entity == null) { throw new ArgumentNullException(nameof(_entity)); }

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            _primaryKey ??= properties.FirstOrDefault()?.Name
                           ?? throw new InvalidOperationException("Không tìm thấy property nào.");

            var pkProp = properties.FirstOrDefault(p => p.Name.Equals(_primaryKey, StringComparison.OrdinalIgnoreCase));

            if (pkProp == null)
            {
                throw new ArgumentException($"Không tìm thấy property khóa chính '{_primaryKey}'.");
            }

            var pkValue = pkProp.GetValue(_entity);

            if (IsNullOrEmpty(pkValue))
            {
                throw new InvalidOperationException($"Giá trị khóa chính '{_primaryKey}' bị null hoặc rỗng.");
            }

            return $"DELETE FROM {_tableName} WHERE [{_primaryKey}] = {FormatValue(pkValue)}";
        }

        public string BuildDeleteByCondition<T>(T _whereEntity, string? _tableName = "")
        {
            if (_whereEntity == null) { throw new ArgumentNullException(nameof(_whereEntity)); }

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var whereClauses = BuildWhereClauses(_whereEntity, properties);
            if (whereClauses.Count == 0)
            {
                throw new InvalidOperationException("Không có điều kiện WHERE nào (tránh xóa toàn bộ bảng).");
            }

            return $"DELETE FROM {_tableName} WHERE {string.Join(" AND ", whereClauses)}";
        }

        public string BuildExecute(string spName, object? parameters = null)
        {
            if (string.IsNullOrWhiteSpace(spName))
            {
                throw new ArgumentException("Tên stored procedure không được để trống.");
            }

            //EXECUTE
            if (parameters == null) { return $"EXEC {spName}"; }

            var props = parameters.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

            var paramList = new List<string>();

            foreach (var prop in props)
            {
                var value = prop.GetValue(parameters);
                if (IsNullOrEmpty(value!)) { continue; }          // bỏ param null/empty

                // Hỗ trợ cả @ParamName hoặc ParamName
                string paramName = prop.Name.StartsWith("@") ? prop.Name : "@" + prop.Name;
                paramList.Add($"{paramName} = {FormatValue(value!)}");
            }

            if (paramList.Count == 0) { return $"EXEC {spName}"; }

            return $"EXEC {spName} {string.Join(", ", paramList)}";
        }

        // ==================== Helper ====================

        /// <summary>
        /// Xây dựng các mệnh đề đẳng thức cho các giá trị thuộc tính khác rỗng.
        /// </summary>
        /// <typeparam name="T">Kiểu của thực thể chứa các giá trị.</typeparam>
        /// <param name="_whereEntity">Thực thể mà các giá trị thuộc tính của nó được sử dụng để xây dựng các mệnh đề.</param>
        /// <param name="_properties">Các thuộc tính cần kiểm tra.</param>
        /// <returns>Danh sách các mệnh đề đẳng thức được định dạng dành cho các thuộc tính có giá trị khác rỗng.</returns>
        private static List<string> BuildWhereClauses<T>(T _whereEntity, PropertyInfo[] _properties)
        {
            var whereClauses = new List<string>();

            foreach (var prop in _properties)
            {
                var value = prop.GetValue(_whereEntity);
                if (IsNullOrEmpty(value!)) { continue; }

                whereClauses.Add($"[{prop.Name}] = {FormatValue(value!)}");
            }

            return whereClauses;
        }

        /// <summary>
        /// Gets the table name derived from a type.
        /// </summary>
        /// <remarks>The prefix comparison is case-insensitive.</remarks>
        /// <param name="_type">The type used to derive the table name.</param>
        /// <param name="_name">The prefix to remove from the type name.</param>
        /// <returns>The type name with the specified prefix removed, if present.</returns>
        private static string GetTableName(Type _type, string _name = "En_")
        {
            var name = _type.Name;
            if (name.StartsWith($"{_name}", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(3);
            }
            return name;
        }

        /// <summary>
        /// Lấy danh sách property có thể ghi của class, loại bỏ các property chỉ đọc và indexer
        /// </summary>
        /// <param name="_type"></param>
        /// <returns></returns>
        private static PropertyInfo[] GetWritableProperties(Type _type)
        {
            return _type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                       .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0).ToArray();
        }

        /// <summary>
        /// Kiểm tra null hoặc string.Empty
        /// </summary>
        private static bool IsNullOrEmpty(object _value)
        {
            if (_value == null) { return true; }
            if (_value is string s && string.IsNullOrEmpty(s)) { return true; }
            return false;
        }

        /// <summary>
        /// Định dạng giá trị cho SQL
        /// </summary>
        /// <param name="_value"></param>
        /// <returns></returns>
        private static string FormatValue(object _value)
        {
            // Đến đây _value chắc chắn không null/empty
            switch (_value)
            {
                case string s:
                    // Thêm N phía trước để hỗ trợ Unicode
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

        /// <summary>
        /// Thoát các dấu nháy đơn trong giá trị chuỗi dành cho SQL
        /// </summary>
        /// <param name="_value"></param>
        /// <returns></returns>
        private static string Escape(string _value)
        {
            return _value?.Replace("'", "''") ?? "";
        }

        public string IsNullValues(string _value, int _type = 0)
        {
            string result = $"{_value?.Trim()}";
            if (_value == null || _value.Length == 0)
            {
                result = "NULL";
            }
            else
            {
                if (_type == 1) // int
                {
                    result = $"{_value?.Trim()}";
                }
                else
                {
                    result = $"N'{_value?.Trim()}'";
                }
            }
            return result;
        }
    }
}
