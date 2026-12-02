using Contellation.General.Converters;
using Contellation.General.Interfaces.Server;
using System.Collections.Concurrent;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;

namespace Contellation.Genaral.Connect.SQLServer
{
    internal class SqlExecute : In_SqlExecute
    {
        // Cache các property ghi được của từng kiểu để không phải reflection lại mỗi dòng
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> WritablePropertiesCache = new();

        private readonly string Connect;

        public SqlExecute(string _connectionString)
        {
            Connect = _connectionString ?? throw new ArgumentNullException(nameof(_connectionString));
        }

        public async Task<DataTable> GetDataTableAsync(string _sql)
        {
            var dt = new DataTable();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(_sql, con);
            da.Fill(dt);

            return dt;
        }

        public async Task<DataSet> GetDataSetTableAsync(string _sql)
        {
            var ds = new DataSet();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(_sql, con);
            da.Fill(ds);

            return ds;
        }

        public async Task<IList<T?>> GetDataReader<T>(string _sql, Func<T> _factory)
        {
            var data = new List<T?>();

            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(_sql, con);
            using var reader = await cmd.ExecuteReaderAsync();

            var columnNames = GetColumnNames(reader);
            while (await reader.ReadAsync())
            {
                data.Add(MapToObject(reader, columnNames, _factory));
            }

            return data;
        }

        public async Task<T?> GetDataReaderSingle<T>(string _sql, Func<T> _factory)
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(_sql, con);
            using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow);

            if (await reader.ReadAsync())
            {
                return MapToObject(reader, GetColumnNames(reader), _factory);
            }

            return default;
        }

        public async Task<List<T>> GetListData<T>(string _sql)
        {
            // Trước đây kết quả của GetDataTableAsync không được gán vào dt nên danh sách luôn rỗng.
            // Lỗi SQL giờ được ném ra cho nơi gọi xử lý thay vì bị nuốt và trả về danh sách rỗng.
            DataTable dt = await GetDataTableAsync(_sql);

            var list = new List<T>(dt.Rows.Count);
            foreach (DataRow row in dt.Rows)
            {
                list.Add(GetItem<T>(row));
            }

            return list;
        }

        public async Task<object> ExecuteData(string _sql, string _type = "ExecuteNonQuery")
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(_sql, con);

            return _type switch
            {
                "ExecuteNonQuery" => await cmd.ExecuteNonQueryAsync(),
                "ExecuteScalar" => (await cmd.ExecuteScalarAsync())!,
                _ => throw new ArgumentException($"Loại thực thi không hợp lệ: '{_type}'. Chỉ hỗ trợ ExecuteNonQuery hoặc ExecuteScalar.", nameof(_type))
            };
        }

        public async Task ExecBulkCopy<T>(IList<T> _list, string _destinationTableName)
        {
            if (_list == null || _list.Count == 0)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_destinationTableName))
            {
                _destinationTableName = typeof(T).Name;
            }

            DataTable dt = TypeData.ConvertListToDataTable(_list as List<T> ?? _list.ToList());

            using var con = await OpenConnectionAsync();
            using var bulkCopy = new SqlBulkCopy(con) { DestinationTableName = _destinationTableName };

            // Nếu tên cột trong DB khác tên property: bulkCopy.ColumnMappings.Add("PropertyName", "ColumnNameInDB");
            await bulkCopy.WriteToServerAsync(dt);
        }

        /// <summary>
        /// Lấy giá trị đầu tiên (dòng đầu, cột đầu) và đổi sang kiểu T. Trả về default nếu kết quả là NULL.
        /// </summary>
        public async Task<T?> Field<T>(string _sql)
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(_sql, con);

            object? result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
            {
                return default;
            }

            return (T?)ChangeTypeSafe(result, typeof(T));
        }

        #region Helpers

        /// <summary>
        /// Mở kết nối mới; nơi gọi dùng using để đóng kết nối khi xong (không cần gọi CloseAsync).
        /// </summary>
        private async Task<SqlConnection> OpenConnectionAsync()
        {
            var con = new SqlConnection(Connect);
            try
            {
                await con.OpenAsync();
                return con;
            }
            catch
            {
                con.Dispose();
                throw;
            }
        }

        private static PropertyInfo[] GetWritableProperties(Type _type)
        {
            return WritablePropertiesCache.GetOrAdd(_type, t =>
                t.GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0).ToArray());
        }

        /// <summary>
        /// Chuyển kiểu dữ liệu an toàn: xử lý nullable, enum và giá trị DBNull.
        /// </summary>
        private static object? ChangeTypeSafe(object? value, Type _targetType)
        {
            if (value == null || value == DBNull.Value)
                return null;

            // decimal? -> decimal
            Type underlyingType = Nullable.GetUnderlyingType(_targetType) ?? _targetType;

            if (underlyingType == value.GetType())
                return value;

            if (underlyingType.IsEnum)
                return Enum.ToObject(underlyingType, value);

            return Convert.ChangeType(value, underlyingType);
        }

        /// <summary>
        /// Gán giá trị vào property, bỏ qua NULL (giữ nguyên giá trị mặc định của object).
        /// </summary>
        private static void SetPropertyValue(object _target, PropertyInfo _prop, object? _value)
        {
            if (_value == null || _value == DBNull.Value)
                return;

            _prop.SetValue(_target, ChangeTypeSafe(_value, _prop.PropertyType));
        }

        /// <summary>
        /// Chuyển một DataRow thành đối tượng T, khớp cột với property theo tên (không phân biệt hoa thường).
        /// </summary>
        private static T GetItem<T>(DataRow _dr)
        {
            T obj = Activator.CreateInstance<T>();

            foreach (PropertyInfo prop in GetWritableProperties(typeof(T)))
            {
                if (_dr.Table.Columns.Contains(prop.Name))
                {
                    SetPropertyValue(obj!, prop, _dr[prop.Name]);
                }
            }

            return obj;
        }

        private static HashSet<string> GetColumnNames(SqlDataReader _reader)
        {
            var columnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _reader.FieldCount; i++)
            {
                columnNames.Add(_reader.GetName(i));
            }
            return columnNames;
        }

        private static T MapToObject<T>(SqlDataReader _reader, HashSet<string> _columnNames, Func<T> _factory)
        {
            T obj = _factory();

            foreach (PropertyInfo prop in GetWritableProperties(typeof(T)))
            {
                if (_columnNames.Contains(prop.Name))
                {
                    SetPropertyValue(obj!, prop, _reader[prop.Name]);
                }
            }

            return obj;
        }

        #endregion
    }
}
