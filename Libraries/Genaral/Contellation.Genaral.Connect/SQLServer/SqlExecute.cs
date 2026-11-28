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

        public SqlExecute(string connectionString)
        {
            Connect = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public async Task<DataTable> GetDataTableAsync(string sql)
        {
            var dt = new DataTable();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(sql, con);
            da.Fill(dt);

            return dt;
        }

        public async Task<DataSet> GetDataSetTableAsync(string sql)
        {
            var ds = new DataSet();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(sql, con);
            da.Fill(ds);

            return ds;
        }

        public async Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory)
        {
            var data = new List<T?>();

            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(sql, con);
            using var reader = await cmd.ExecuteReaderAsync();

            var columnNames = GetColumnNames(reader);
            while (await reader.ReadAsync())
            {
                data.Add(MapToObject(reader, columnNames, factory));
            }

            return data;
        }

        public async Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory)
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(sql, con);
            using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow);

            if (await reader.ReadAsync())
            {
                return MapToObject(reader, GetColumnNames(reader), factory);
            }

            return default;
        }

        public async Task<List<T>> GetListData<T>(string sql)
        {
            // Trước đây kết quả của GetDataTableAsync không được gán vào dt nên danh sách luôn rỗng.
            // Lỗi SQL giờ được ném ra cho nơi gọi xử lý thay vì bị nuốt và trả về danh sách rỗng.
            DataTable dt = await GetDataTableAsync(sql);

            var list = new List<T>(dt.Rows.Count);
            foreach (DataRow row in dt.Rows)
            {
                list.Add(GetItem<T>(row));
            }

            return list;
        }

        public async Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery")
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(sql, con);

            return type switch
            {
                "ExecuteNonQuery" => await cmd.ExecuteNonQueryAsync(),
                "ExecuteScalar" => (await cmd.ExecuteScalarAsync())!,
                _ => throw new ArgumentException($"Loại thực thi không hợp lệ: '{type}'. Chỉ hỗ trợ ExecuteNonQuery hoặc ExecuteScalar.", nameof(type))
            };
        }

        public async Task ExecBulkCopy<T>(IList<T> list, string destinationTableName)
        {
            if (list == null || list.Count == 0)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(destinationTableName))
            {
                destinationTableName = typeof(T).Name;
            }

            DataTable dt = TypeData.ConvertListToDataTable(list as List<T> ?? list.ToList());

            using var con = await OpenConnectionAsync();
            using var bulkCopy = new SqlBulkCopy(con) { DestinationTableName = destinationTableName };

            // Nếu tên cột trong DB khác tên property: bulkCopy.ColumnMappings.Add("PropertyName", "ColumnNameInDB");
            await bulkCopy.WriteToServerAsync(dt);
        }

        /// <summary>
        /// Lấy giá trị đầu tiên (dòng đầu, cột đầu) và đổi sang kiểu T. Trả về default nếu kết quả là NULL.
        /// </summary>
        public async Task<T?> Field<T>(string sql)
        {
            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(sql, con);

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

        private static PropertyInfo[] GetWritableProperties(Type type)
        {
            return WritablePropertiesCache.GetOrAdd(type, t =>
                t.GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0).ToArray());
        }

        /// <summary>
        /// Chuyển kiểu dữ liệu an toàn: xử lý nullable, enum và giá trị DBNull.
        /// </summary>
        private static object? ChangeTypeSafe(object? value, Type targetType)
        {
            if (value == null || value == DBNull.Value)
                return null;

            // decimal? -> decimal
            Type underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (underlyingType == value.GetType())
                return value;

            if (underlyingType.IsEnum)
                return Enum.ToObject(underlyingType, value);

            return Convert.ChangeType(value, underlyingType);
        }

        /// <summary>
        /// Gán giá trị vào property, bỏ qua NULL (giữ nguyên giá trị mặc định của object).
        /// </summary>
        private static void SetPropertyValue(object target, PropertyInfo prop, object? value)
        {
            if (value == null || value == DBNull.Value)
                return;

            prop.SetValue(target, ChangeTypeSafe(value, prop.PropertyType));
        }

        /// <summary>
        /// Chuyển một DataRow thành đối tượng T, khớp cột với property theo tên (không phân biệt hoa thường).
        /// </summary>
        private static T GetItem<T>(DataRow dr)
        {
            T obj = Activator.CreateInstance<T>();

            foreach (PropertyInfo prop in GetWritableProperties(typeof(T)))
            {
                if (dr.Table.Columns.Contains(prop.Name))
                {
                    SetPropertyValue(obj!, prop, dr[prop.Name]);
                }
            }

            return obj;
        }

        private static HashSet<string> GetColumnNames(SqlDataReader reader)
        {
            var columnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }
            return columnNames;
        }

        private static T MapToObject<T>(SqlDataReader reader, HashSet<string> columnNames, Func<T> factory)
        {
            T obj = factory();

            foreach (PropertyInfo prop in GetWritableProperties(typeof(T)))
            {
                if (columnNames.Contains(prop.Name))
                {
                    SetPropertyValue(obj!, prop, reader[prop.Name]);
                }
            }

            return obj;
        }

        #endregion
    }
}
