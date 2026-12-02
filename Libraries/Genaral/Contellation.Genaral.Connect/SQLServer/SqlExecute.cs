using Contellation.General.Converters;
using Contellation.General.Interfaces.Server;
using System.Collections.Concurrent;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Reflection;

namespace Contellation.Genaral.Connect.SQLServer
{
    /// <summary>
    /// Cài đặt <see cref="In_SqlExecute"/>: mở kết nối SQL Server (<c>System.Data.SqlClient</c>), chạy câu lệnh SQL bất đồng bộ
    /// và trả kết quả dạng <see cref="DataTable"/>, <see cref="DataSet"/>, object, danh sách object hoặc một giá trị đơn.
    /// </summary>
    /// <remarks>
    /// Lớp này <c>internal</c>; lấy đối tượng qua <c>In_Connect.SqlExecute</c> sau khi gọi <c>StringConnectSqlServer</c>.
    /// Mỗi lần gọi mở một kết nối mới và đóng ngay khi xong; lỗi SQL được ném ra cho nơi gọi xử lý.
    /// </remarks>
    internal class SqlExecute : In_SqlExecute
    {
        // Cache các property ghi được của từng kiểu để không phải reflection lại mỗi dòng
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> WritablePropertiesCache = new();

        private readonly string Connect;

        /// <summary>
        /// Tạo đối tượng thực thi SQL với chuỗi kết nối cho trước (chưa mở kết nối nào).
        /// </summary>
        /// <param name="_connectionString"> Chuỗi kết nối SQL Server, thường lấy từ <c>Connect.StringConnect</c>. </param>
        /// <exception cref="ArgumentNullException"> <paramref name="_connectionString"/> là null. </exception>
        public SqlExecute(string _connectionString)
        {
            Connect = _connectionString ?? throw new ArgumentNullException(nameof(_connectionString));
        }

        /// <summary>
        /// Chạy câu lệnh SQL (thường là SELECT) và trả kết quả dạng <see cref="DataTable"/>.
        /// </summary>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> <see cref="DataTable"/> chứa kết quả; không có dòng nào nếu truy vấn không trả dữ liệu. </returns>
        /// <example>
        /// <code>
        /// DataTable dt = await db.GetDataTableAsync("SELECT * FROM [DA]");
        /// </code>
        /// </example>
        public async Task<DataTable> GetDataTableAsync(string _sql)
        {
            var dt = new DataTable();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(_sql, con);
            da.Fill(dt);

            return dt;
        }

        /// <summary>
        /// Chạy câu lệnh SQL và trả kết quả dạng <see cref="DataSet"/>, dùng khi câu lệnh trả về nhiều bảng.
        /// </summary>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi (có thể gồm nhiều câu SELECT). </param>
        /// <returns> <see cref="DataSet"/> chứa các bảng kết quả theo thứ tự trả về. </returns>
        /// <example>
        /// <code>
        /// DataSet ds = await db.GetDataSetTableAsync("SELECT * FROM [DA]; SELECT * FROM [Users]");
        /// </code>
        /// </example>
        public async Task<DataSet> GetDataSetTableAsync(string _sql)
        {
            var ds = new DataSet();

            using var con = await OpenConnectionAsync();
            using var da = new SqlDataAdapter(_sql, con);
            da.Fill(ds);

            return ds;
        }

        /// <summary>
        /// Chạy câu lệnh SQL bằng DataReader và chuyển từng dòng thành một object kiểu <typeparamref name="T"/>.
        /// Cột khớp với property theo tên (không phân biệt hoa thường); cột NULL thì property giữ giá trị mặc định do <paramref name="_factory"/> tạo.
        /// Property được map theo kiểu thật của object mà <paramref name="_factory"/> trả về, nên <typeparamref name="T"/> có thể là interface.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trả về (lớp hoặc interface). </typeparam>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="_factory"> Hàm tạo một object mới cho mỗi dòng, ví dụ <c>() =&gt; new En_DA()</c>. </param>
        /// <returns> Danh sách object, mỗi dòng kết quả một phần tử; rỗng nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// IList&lt;In_ShipLine?&gt; list = await db.GetDataReader&lt;In_ShipLine&gt;(sql, () =&gt; new En_ShipLine());
        /// </code>
        /// </example>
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

        /// <summary>
        /// Giống <see cref="GetDataReader{T}"/> nhưng chỉ lấy dòng đầu tiên của kết quả.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trả về (lớp hoặc interface). </typeparam>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="_factory"> Hàm tạo object mới, ví dụ <c>() =&gt; new En_DA()</c>. </param>
        /// <returns> Object được map từ dòng đầu tiên; <c>default</c> (null với kiểu tham chiếu) nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// En_DA? one = await db.GetDataReaderSingle(sql, () =&gt; new En_DA());
        /// </code>
        /// </example>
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

        /// <summary>
        /// Chạy câu lệnh SQL và chuyển mỗi dòng thành một object kiểu <typeparamref name="T"/> (qua <see cref="DataTable"/>).
        /// Cột khớp với property theo tên (không phân biệt hoa thường); cột NULL thì property giữ giá trị mặc định của constructor.
        /// </summary>
        /// <typeparam name="T"> Kiểu lớp cụ thể có constructor không tham số (không dùng interface hoặc lớp abstract). </typeparam>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> Danh sách object kiểu <typeparamref name="T"/>; rỗng nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// List&lt;En_DA&gt; all = await db.GetListData&lt;En_DA&gt;(sql);
        /// </code>
        /// </example>
        public async Task<List<T>> GetListData<T>(string _sql)
        {
            DataTable dt = await GetDataTableAsync(_sql);

            var list = new List<T>(dt.Rows.Count);
            foreach (DataRow row in dt.Rows)
            {
                list.Add(GetItem<T>(row));
            }

            return list;
        }

        /// <summary>
        /// Thực thi câu lệnh SQL theo loại được chỉ định: <c>"ExecuteNonQuery"</c> (mặc định) hoặc <c>"ExecuteScalar"</c>.
        /// </summary>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="_type"> <c>"ExecuteNonQuery"</c> hoặc <c>"ExecuteScalar"</c> (không phân biệt hoa thường). </param>
        /// <returns>
        /// <c>ExecuteNonQuery</c>: số dòng bị ảnh hưởng (<see cref="int"/> được box thành object).
        /// <c>ExecuteScalar</c>: giá trị ở dòng đầu, cột đầu; trả về <see cref="DBNull.Value"/> nếu không có dòng hoặc giá trị là NULL
        /// (không bao giờ trả về null).
        /// </returns>
        /// <exception cref="ArgumentException"> <paramref name="_type"/> không hợp lệ (được kiểm tra trước khi mở kết nối). </exception>
        /// <example>
        /// <code>
        /// int rows = (int)await db.ExecuteData(updateSql);
        /// object count = await db.ExecuteData("SELECT COUNT(*) FROM [DA]", "ExecuteScalar");
        /// </code>
        /// </example>
        public async Task<object> ExecuteData(string _sql, string _type = "ExecuteNonQuery")
        {
            bool isNonQuery = string.Equals(_type, "ExecuteNonQuery", StringComparison.OrdinalIgnoreCase);
            bool isScalar = string.Equals(_type, "ExecuteScalar", StringComparison.OrdinalIgnoreCase);

            if (!isNonQuery && !isScalar)
            {
                throw new ArgumentException($"Loại thực thi không hợp lệ: '{_type}'. Chỉ hỗ trợ ExecuteNonQuery hoặc ExecuteScalar.", nameof(_type));
            }

            using var con = await OpenConnectionAsync();
            using var cmd = new SqlCommand(_sql, con);

            if (isNonQuery)
            {
                return await cmd.ExecuteNonQueryAsync();
            }

            // ExecuteScalarAsync trả về null khi không có dòng nào; đổi thành DBNull.Value để kết quả luôn khác null
            return await cmd.ExecuteScalarAsync() ?? DBNull.Value;
        }

        /// <summary>
        /// Chèn hàng loạt danh sách object vào bảng đích bằng <see cref="SqlBulkCopy"/>.
        /// Mỗi property public của <typeparamref name="T"/> được ghép với cột cùng tên trong bảng (theo tên, không theo thứ tự).
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trong danh sách. </typeparam>
        /// <param name="_list"> Danh sách cần chèn; null hoặc rỗng thì không làm gì. </param>
        /// <param name="_destinationTableName">
        /// Tên bảng đích. Null hoặc trống thì lấy theo tên kiểu <typeparamref name="T"/> đã bỏ tiền tố
        /// <c>In_</c> / <c>En_</c> bằng <see cref="QuerySQLServer.GetTableName"/> (ví dụ <c>En_DA</c> thành <c>DA</c>).
        /// </param>
        /// <returns> Task hoàn thành khi đã ghi xong dữ liệu. </returns>
        /// <exception cref="InvalidOperationException"> Một property public không có cột cùng tên trong bảng đích. </exception>
        /// <example>
        /// <code>
        /// await db.ExecBulkCopy(listEntities, "DA");
        /// await db.ExecBulkCopy(listEntities, null);   // bảng đích lấy theo tên kiểu
        /// </code>
        /// </example>
        public async Task ExecBulkCopy<T>(IList<T> _list, string? _destinationTableName)
        {
            if (_list == null || _list.Count == 0)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_destinationTableName))
            {
                _destinationTableName = QuerySQLServer.GetTableName(typeof(T));
            }

            DataTable dt = TypeData.ConvertListToDataTable(_list);

            using var con = await OpenConnectionAsync();
            using var bulkCopy = new SqlBulkCopy(con) { DestinationTableName = _destinationTableName };

            // Ghép cột theo tên: nếu không khai báo thì SqlBulkCopy ghép theo thứ tự cột, dễ chèn nhầm cột khi thứ tự khác DB.
            foreach (DataColumn column in dt.Columns)
            {
                bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
            }

            await bulkCopy.WriteToServerAsync(dt);
        }

        /// <summary>
        /// Lấy giá trị đầu tiên (dòng đầu, cột đầu) và đổi sang kiểu <typeparamref name="T"/>.
        /// Hàm này không nằm trong <see cref="In_SqlExecute"/>; qua interface hãy dùng <c>ExecuteData(sql, "ExecuteScalar")</c>.
        /// </summary>
        /// <typeparam name="T"> Kiểu giá trị mong muốn (hỗ trợ nullable và enum). </typeparam>
        /// <param name="_sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> Giá trị đã đổi kiểu; <c>default</c> nếu không có dòng nào hoặc giá trị là NULL. </returns>
        /// <example>
        /// <code>
        /// int? count = await sqlExecute.Field&lt;int&gt;("SELECT COUNT(*) FROM [DA]");
        /// </code>
        /// </example>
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
        /// Mở kết nối mới; nơi gọi dùng <c>using</c> để đóng kết nối khi xong (không cần gọi CloseAsync).
        /// Nếu mở kết nối thất bại thì giải phóng kết nối trước khi ném lỗi.
        /// </summary>
        /// <returns> Kết nối <see cref="SqlConnection"/> đã mở. </returns>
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

        /// <summary>
        /// Lấy các property public ghi được (bỏ indexer) của một kiểu, có cache theo kiểu.
        /// </summary>
        /// <param name="_type"> Kiểu cần lấy property. </param>
        /// <returns> Mảng property có thể gán giá trị. </returns>
        private static PropertyInfo[] GetWritableProperties(Type _type)
        {
            return WritablePropertiesCache.GetOrAdd(_type, t =>
                t.GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0).ToArray());
        }

        /// <summary>
        /// Chuyển kiểu dữ liệu an toàn (theo <see cref="CultureInfo.InvariantCulture"/>): xử lý nullable, enum (từ số hoặc tên),
        /// Guid (từ chuỗi), <see cref="DateOnly"/> / <see cref="TimeOnly"/> (từ <see cref="DateTime"/> / <see cref="TimeSpan"/>) và giá trị DBNull.
        /// </summary>
        /// <param name="_value"> Giá trị nguồn (thường lấy từ cơ sở dữ liệu). </param>
        /// <param name="_targetType"> Kiểu đích (có thể là kiểu nullable). </param>
        /// <returns> Giá trị đã đổi kiểu; null nếu giá trị nguồn là null hoặc DBNull. </returns>
        private static object? ChangeTypeSafe(object? _value, Type _targetType)
        {
            if (_value == null || _value == DBNull.Value)
                return null;

            // decimal? -> decimal
            Type underlyingType = Nullable.GetUnderlyingType(_targetType) ?? _targetType;

            if (underlyingType.IsInstanceOfType(_value))
                return _value;

            if (underlyingType.IsEnum)
            {
                if (_value is string enumName)
                    return Enum.Parse(underlyingType, enumName, true);

                return Enum.ToObject(underlyingType,
                    Convert.ChangeType(_value, Enum.GetUnderlyingType(underlyingType), CultureInfo.InvariantCulture));
            }

            if (underlyingType == typeof(Guid) && _value is string guidText)
                return Guid.Parse(guidText);

            if (underlyingType == typeof(DateOnly) && _value is DateTime dateValue)
                return DateOnly.FromDateTime(dateValue);

            if (underlyingType == typeof(TimeOnly) && _value is TimeSpan timeValue)
                return TimeOnly.FromTimeSpan(timeValue);

            return Convert.ChangeType(_value, underlyingType, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gán giá trị vào property, bỏ qua NULL (giữ nguyên giá trị mặc định của object).
        /// </summary>
        /// <param name="_target"> Object cần gán giá trị. </param>
        /// <param name="_prop"> Property đích. </param>
        /// <param name="_value"> Giá trị nguồn; null hoặc DBNull thì không làm gì. </param>
        private static void SetPropertyValue(object _target, PropertyInfo _prop, object? _value)
        {
            if (_value == null || _value == DBNull.Value)
                return;

            _prop.SetValue(_target, ChangeTypeSafe(_value, _prop.PropertyType));
        }

        /// <summary>
        /// Chuyển một <see cref="DataRow"/> thành object kiểu <typeparamref name="T"/> (tạo bằng constructor không tham số),
        /// khớp cột với property theo tên (không phân biệt hoa thường).
        /// </summary>
        /// <typeparam name="T"> Kiểu lớp cụ thể có constructor không tham số. </typeparam>
        /// <param name="_dr"> Dòng dữ liệu nguồn. </param>
        /// <returns> Object đã được gán giá trị từ dòng. </returns>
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

        /// <summary>
        /// Lấy tên tất cả các cột của kết quả đang đọc (không phân biệt hoa thường).
        /// </summary>
        /// <param name="_reader"> DataReader đang mở. </param>
        /// <returns> Tập tên cột. </returns>
        private static HashSet<string> GetColumnNames(SqlDataReader _reader)
        {
            var columnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _reader.FieldCount; i++)
            {
                columnNames.Add(_reader.GetName(i));
            }
            return columnNames;
        }

        /// <summary>
        /// Tạo một object bằng <paramref name="_factory"/> rồi gán giá trị từ dòng hiện tại của DataReader.
        /// Property được lấy theo kiểu thật của object được tạo (không theo <typeparamref name="T"/>),
        /// nên với <typeparamref name="T"/> là interface vẫn gán được cả property thừa kế từ interface cha và lớp cha.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trả về (lớp hoặc interface). </typeparam>
        /// <param name="_reader"> DataReader đang đứng ở dòng cần đọc. </param>
        /// <param name="_columnNames"> Tên các cột của kết quả (từ <see cref="GetColumnNames"/>). </param>
        /// <param name="_factory"> Hàm tạo object mới. </param>
        /// <returns> Object đã được gán giá trị. </returns>
        private static T MapToObject<T>(SqlDataReader _reader, HashSet<string> _columnNames, Func<T> _factory)
        {
            T obj = _factory();
            if (obj == null)
                return obj;

            foreach (PropertyInfo prop in GetWritableProperties(obj.GetType()))
            {
                if (_columnNames.Contains(prop.Name))
                {
                    SetPropertyValue(obj, prop, _reader[prop.Name]);
                }
            }

            return obj;
        }

        #endregion
    }
}
