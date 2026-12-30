// Thay đổi: Viết lại hoàn toàn SqlExecute sử dụng trình điều khiển MS-TDS 7.4 thuần .NET (Contellation.Genaral.Servers.Tds),
// loại bỏ hoàn toàn phụ thuộc thư viện ngoài System.Data.SqlClient / Microsoft.Data.SqlClient.
// Bổ sung truy vấn có tham số (RPC sp_executesql chống SQL Injection), CancellationToken, connection pooling và giao dịch.
using Contellation.Genaral.Servers.Tds;
using Contellation.General.Converters;
using Contellation.Genaral.Heplers;
using Contellation.Genaral.Servers.SQLServer;
using Contellation.General.Interfaces.Server;
using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Contellation.Genaral.Servers
{
    /// <summary>
    /// Phạm vi làm việc trong một giao dịch SQL Server, cho phép thực thi nhiều câu lệnh có tham số trên cùng một kết nối
    /// và cùng một giao dịch.
    /// </summary>
    public sealed class SqlServerTransactionScope
    {
        private readonly SqlServerConnection _connection;

        internal SqlServerTransactionScope(SqlServerConnection connection)
        {
            _connection = connection;
        }

        /// <summary>Thực thi câu lệnh SQL (INSERT/UPDATE/DELETE) có tham số trong giao dịch hiện tại.</summary>
        public async Task<int> ExecuteNonQueryAsync(string sql, object? parameters = null, CancellationToken ct = default)
        {
            IReadOnlyList<SqlServerParameter> list = SqlServerParameter.FromObject(parameters);
            TdsExecutionResult res = await _connection.ExecuteParameterizedAsync(sql, list, ct).ConfigureAwait(false);
            return (int)res.RowsAffected;
        }

        /// <summary>Thực thi câu lệnh SQL trả về một giá trị đơn trong giao dịch hiện tại.</summary>
        public async Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CancellationToken ct = default)
        {
            IReadOnlyList<SqlServerParameter> list = SqlServerParameter.FromObject(parameters);
            TdsExecutionResult res = await _connection.ExecuteParameterizedAsync(sql, list, ct).ConfigureAwait(false);
            object? raw = SqlExecute.ExtractScalar(res);
            return (T?)SqlExecute.ChangeTypeSafe(raw, typeof(T));
        }

        /// <summary>Thực thi câu lệnh SELECT có tham số trả về <see cref="DataTable"/> trong giao dịch hiện tại.</summary>
        public async Task<DataTable> GetDataTableAsync(string sql, object? parameters = null, CancellationToken ct = default)
        {
            IReadOnlyList<SqlServerParameter> list = SqlServerParameter.FromObject(parameters);
            TdsExecutionResult res = await _connection.ExecuteParameterizedAsync(sql, list, ct).ConfigureAwait(false);
            return res.ToFirstDataTable();
        }
    }

    /// <summary>
    /// Cài đặt <see cref="In_SqlExecute"/> sử dụng trình điều khiển MS-TDS 7.4 thuần .NET (0 thư viện ngoài):
    /// hỗ trợ TLS 1.2/1.3, connection pooling, truy vấn tham số hóa chống SQL Injection, CancellationToken và giao dịch.
    /// </summary>
    // Thay đổi: Mở phạm vi thành public để nơi gọi có thể dùng trực tiếp cả các hàm mở rộng (transaction, options) ngoài In_SqlExecute.
    public class SqlExecute : In_SqlExecute
    {
        // Thay đổi: Đổi tên biến private sang _camelCase theo CODING_CONVENTIONS.md.
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _writablePropertiesCache = new();
        private readonly SqlServerOptions _options;

        /// <summary>
        /// Tạo đối tượng thực thi SQL với chuỗi kết nối cho trước (chưa mở kết nối TCP nào).
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối SQL Server, thường lấy từ <c>Connect.StringConnect</c>.</param>
        public SqlExecute(string connectionString)
            : this(SqlServerOptions.Parse(connectionString ?? throw new ArgumentNullException(nameof(connectionString))))
        {
        }

        /// <summary>
        /// Tạo đối tượng thực thi SQL với cấu hình <see cref="SqlServerOptions"/> có kiểu mạnh.
        /// </summary>
        public SqlExecute(SqlServerOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>Cấu hình kết nối hiện tại (đã ẩn mật khẩu khi gọi <c>ToString()</c>).</summary>
        public SqlServerOptions Options => _options;

        #region Cài đặt tương thích ngược In_SqlExecute

        /// <inheritdoc />
        public Task<DataTable> GetDataTableAsync(string sql) =>
            GetDataTableAsync(sql, parameters: null, ct: CancellationToken.None);

        /// <inheritdoc />
        public Task<DataSet> GetDataSetTableAsync(string sql) =>
            GetDataSetTableAsync(sql, parameters: null, ct: CancellationToken.None);

        /// <inheritdoc />
        public Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory) =>
            GetDataReaderAsync(sql, factory, parameters: null, ct: CancellationToken.None);

        /// <inheritdoc />
        public Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory) =>
            GetDataReaderSingleAsync(sql, factory, parameters: null, ct: CancellationToken.None);

        /// <inheritdoc />
        public Task<List<T>> GetListData<T>(string sql) =>
            GetListDataAsync<T>(sql, parameters: null, ct: CancellationToken.None);

        /// <inheritdoc />
        public async Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery")
        {
            if (string.Equals(type, "ExecuteScalar", StringComparison.OrdinalIgnoreCase))
            {
                object? val = await ExecuteScalarAsync<object>(sql).ConfigureAwait(false);
                return val ?? DBNull.Value;
            }

            if (string.Equals(type, "ExecuteNonQuery", StringComparison.OrdinalIgnoreCase))
            {
                return await ExecuteNonQueryAsync(sql).ConfigureAwait(false);
            }

            throw new ArgumentException(
                $"Loại thực thi '{type}' không hợp lệ. Chỉ chấp nhận 'ExecuteNonQuery' hoặc 'ExecuteScalar'.",
                nameof(type));
        }

        /// <summary>
        /// Ghi hàng loạt danh sách <paramref name="list"/> vào bảng đích bằng các lô INSERT tham số hóa trong một giao dịch duy nhất
        /// (chống SQL Injection, tự động Rollback nếu lỗi, không phụ thuộc SqlBulkCopy của thư viện ngoài).
        /// </summary>
        public async Task ExecBulkCopy<T>(IList<T> list, string? destinationTableName)
        {
            if (list is null || list.Count == 0)
                return;

            string tableName = string.IsNullOrWhiteSpace(destinationTableName)
                ? QuerySQLServer.GetTableName(typeof(T))
                : destinationTableName.Trim();

            PropertyInfo[] props = GetWritableProperties(typeof(T));
            if (props.Length == 0)
                throw new InvalidOperationException($"Kiểu '{typeof(T).Name}' không có property công khai nào để ghi hàng loạt.");

            string escapedTable = EscapeSqlIdentifier(tableName);
            string columnList = string.Join(", ", props.Select(p => EscapeSqlIdentifier(p.Name)));

            // SQL Server giới hạn tối đa 2.100 tham số mỗi lệnh RPC; giữ ngưỡng an toàn 1.800 tham số/lô.
            int rowsPerBatch = Math.Max(1, Math.Min(1000, 1800 / props.Length));

            await ExecuteInTransactionAsync(async tx =>
            {
                for (int start = 0; start < list.Count; start += rowsPerBatch)
                {
                    int batchCount = Math.Min(rowsPerBatch, list.Count - start);
                    var sb = new StringBuilder();
                    sb.Append("INSERT INTO ").Append(escapedTable).Append(" (").Append(columnList).Append(") VALUES ");

                    var batchParams = new List<SqlServerParameter>(batchCount * props.Length);
                    for (int r = 0; r < batchCount; r++)
                    {
                        if (r > 0) sb.Append(", ");
                        sb.Append('(');
                        T item = list[start + r];

                        for (int c = 0; c < props.Length; c++)
                        {
                            if (c > 0) sb.Append(", ");
                            string pName = $"@p{r}_{c}";
                            sb.Append(pName);
                            object? val = item is null ? null : props[c].GetValue(item);
                            // Sửa: Giữ kiểu thuộc tính khi chèn hàng loạt có giá trị null.
                            batchParams.Add(new SqlServerParameter(pName, val, props[c].PropertyType));
                        }
                        sb.Append(')');
                    }

                    await tx.ExecuteNonQueryAsync(sb.ToString(), batchParams).ConfigureAwait(false);
                }
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Thực thi câu lệnh SQL và trả về giá trị ô đầu tiên đã ép kiểu sang <typeparamref name="T"/>.
        /// </summary>
        public Task<T?> Field<T>(string sql) => ExecuteScalarAsync<T>(sql);

        #endregion

        #region API mở rộng: tham số hóa (chống SQL Injection), CancellationToken & Transaction

        /// <inheritdoc />
        public async Task<DataTable> GetDataTableAsync(string sql, object? parameters, CancellationToken ct = default)
        {
            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            return result.ToFirstDataTable();
        }

        /// <inheritdoc />
        public async Task<DataSet> GetDataSetTableAsync(string sql, object? parameters, CancellationToken ct = default)
        {
            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            return result.ToDataSet();
        }

        /// <inheritdoc />
        public async Task<IList<T?>> GetDataReaderAsync<T>(string sql, Func<T> factory, object? parameters = null, CancellationToken ct = default)
        {
            if (factory is null) throw new ArgumentNullException(nameof(factory));

            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            var list = new List<T?>();
            if (result.ResultSets.Count == 0)
                return list;

            TdsResultSet rs = result.ResultSets[0];
            Dictionary<string, int> colMap = BuildColumnIndexMap(rs);

            foreach (object[] row in rs.Rows)
                list.Add(MapRowToObject(row, colMap, factory));

            return list;
        }

        /// <inheritdoc />
        public async Task<T?> GetDataReaderSingleAsync<T>(string sql, Func<T> factory, object? parameters = null, CancellationToken ct = default)
        {
            if (factory is null) throw new ArgumentNullException(nameof(factory));

            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            if (result.ResultSets.Count == 0 || result.ResultSets[0].Rows.Count == 0)
                return default;

            TdsResultSet rs = result.ResultSets[0];
            Dictionary<string, int> colMap = BuildColumnIndexMap(rs);
            return MapRowToObject(rs.Rows[0], colMap, factory);
        }

        /// <inheritdoc />
        public async Task<List<T>> GetListDataAsync<T>(string sql, object? parameters = null, CancellationToken ct = default)
        {
            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            var list = new List<T>();
            if (result.ResultSets.Count == 0)
                return list;

            TdsResultSet rs = result.ResultSets[0];
            Dictionary<string, int> colMap = BuildColumnIndexMap(rs);
            PropertyInfo[] props = GetWritableProperties(typeof(T));

            foreach (object[] row in rs.Rows)
            {
                T obj = Activator.CreateInstance<T>();
                foreach (PropertyInfo prop in props)
                {
                    if (colMap.TryGetValue(prop.Name, out int idx))
                        SetPropertyValue(obj!, prop, row[idx]);
                }
                list.Add(obj);
            }

            return list;
        }

        /// <inheritdoc />
        public async Task<int> ExecuteNonQueryAsync(string sql, object? parameters = null, CancellationToken ct = default)
        {
            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            return (int)result.RowsAffected;
        }

        /// <inheritdoc />
        public async Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CancellationToken ct = default)
        {
            TdsExecutionResult result = await RunAsync(sql, parameters, ct).ConfigureAwait(false);
            object? raw = ExtractScalar(result);
            return (T?)ChangeTypeSafe(raw, typeof(T));
        }

        /// <inheritdoc />
        public async Task<bool> TestConnectionAsync(CancellationToken ct = default)
        {
            var (success, _) = await TestConnectionWithDetailsAsync(ct).ConfigureAwait(false);
            return success;
        }

        /// <inheritdoc />
        // Thêm mới: Trả kèm thông tin lỗi chi tiết (giai đoạn bắt tay, host:port, ServerEncrypt, TLS) để chẩn đoán nhanh khi kết nối thất bại.
        public async Task<(bool Success, string? ErrorMessage)> TestConnectionWithDetailsAsync(CancellationToken ct = default)
        {
            try
            {
                using PooledConnectionLease lease = await SqlServerConnectionPool.RentAsync(_options, ct).ConfigureAwait(false);
                TdsExecutionResult res = await lease.Connection.ExecuteBatchAsync("SELECT 1", ct).ConfigureAwait(false);
                return (res.Errors.Count == 0, res.Errors.Count > 0 ? string.Join("; ", res.Errors.Select(e => e.Message)) : null);
            }
            catch (Exception ex)
            {
                string detail = ex.InnerException is not null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
                return (false, detail);
            }
        }

        /// <summary>
        /// Chạy một khối công việc trong một giao dịch SQL Server duy nhất; tự động Commit nếu thành công hoặc Rollback nếu có ngoại lệ.
        /// </summary>
        public async Task ExecuteInTransactionAsync(
            Func<SqlServerTransactionScope, Task> work,
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
            CancellationToken ct = default)
        {
            if (work is null) throw new ArgumentNullException(nameof(work));

            using PooledConnectionLease lease = await SqlServerConnectionPool.RentAsync(_options, ct).ConfigureAwait(false);
            await using SqlServerTransaction tx = await lease.Connection.BeginTransactionAsync(isolationLevel, ct).ConfigureAwait(false);

            var scope = new SqlServerTransactionScope(lease.Connection);
            await work(scope).ConfigureAwait(false);
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }

        #endregion

        
        #region API tự sinh truy vấn từ lớp/interface (SqlQueryGenerator + ObjectMapper)

        /// <inheritdoc />
        public async Task<List<T>> SelectAsync<T>(SqlQueryFilter? filter = null, CancellationToken ct = default) where T : class, new()
        {
            // Sửa: Áp phạm vi công ty của request vào bộ lọc trước khi sinh SELECT.
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildSelect(typeof(T), ApplyTenantReadScope(filter));
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return ObjectMapper.MapObjectsToList<T>(table);
        }

        /// <inheritdoc />
        public async Task<List<TInterface>> SelectAsync<TInterface, TClass>(SqlQueryFilter? filter = null, CancellationToken ct = default)
            where TClass : class, TInterface, new()
        {
            // Sửa: Áp phạm vi công ty của request vào bộ lọc trước khi sinh SELECT.
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildSelect(typeof(TClass), ApplyTenantReadScope(filter));
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return ObjectMapper.MapObjectsToList<TInterface, TClass>(table);
        }

        /// <inheritdoc />
        public async Task<T?> SelectByIdAsync<T>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false, CancellationToken ct = default)
            where T : class, new()
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildSelectById(typeof(T), id, ResolveTenantReadScope(allowedCompanyIds), useView);
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return table.Rows.Count == 0 ? null : ObjectMapper.MapObjectToClass<T>(table.Rows[0]);
        }

        /// <inheritdoc />
        public async Task<TInterface?> SelectByIdAsync<TInterface, TClass>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false, CancellationToken ct = default)
            where TClass : class, TInterface, new()
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildSelectById(typeof(TClass), id, ResolveTenantReadScope(allowedCompanyIds), useView);
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return table.Rows.Count == 0 ? default : ObjectMapper.MapObjectToClass<TInterface, TClass>(table.Rows[0]);
        }

        /// <inheritdoc />
        public async Task<int> CountAsync<T>(SqlQueryFilter? filter = null, CancellationToken ct = default) where T : class
        {
            // Sửa: Đếm cũng phải theo phạm vi công ty của request giống SELECT.
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildCount(typeof(T), ApplyTenantReadScope(filter));
            return await ExecuteScalarAsync<int>(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<int> InsertAsync<T>(T entity, CancellationToken ct = default) where T : class
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildInsert(typeof(T), entity, returnIdentity: false);
            return ExecuteNonQueryAsync(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public Task<TKey?> InsertAndGetIdentityAsync<T, TKey>(T entity, CancellationToken ct = default) where T : class
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildInsert(typeof(T), entity, returnIdentity: true);
            return ExecuteScalarAsync<TKey>(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public Task<int> UpdateAsync<T>(T entity, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildUpdate(typeof(T), entity, ResolveTenantWriteScope(allowedCompanyIds));
            return ExecuteNonQueryAsync(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public Task<int> SoftDeleteAsync<T>(object id, string? updatedBy = null, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildSoftDelete(typeof(T), id, updatedBy, ResolveTenantWriteScope(allowedCompanyIds));
            return ExecuteNonQueryAsync(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public Task<int> HardDeleteAsync<T>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildHardDelete(typeof(T), id, ResolveTenantWriteScope(allowedCompanyIds));
            return ExecuteNonQueryAsync(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public async Task<List<TResult>> ExecuteStoredProcedureAsync<TResult>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default)
            where TResult : class, new()
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildStoredProcedure(procedureName, parameters, schema);
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return ObjectMapper.MapObjectsToList<TResult>(table);
        }

        /// <inheritdoc />
        public async Task<List<TInterface>> ExecuteStoredProcedureAsync<TInterface, TClass>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default)
            where TClass : class, TInterface, new()
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildStoredProcedure(procedureName, parameters, schema);
            DataTable table = await GetDataTableAsync(cmd.Sql, cmd.Parameters, ct).ConfigureAwait(false);
            return ObjectMapper.MapObjectsToList<TInterface, TClass>(table);
        }

        /// <inheritdoc />
        public Task<int> ExecuteStoredProcedureNonQueryAsync(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default)
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildStoredProcedure(procedureName, parameters, schema);
            return ExecuteNonQueryAsync(cmd.Sql, cmd.Parameters, ct);
        }

        /// <inheritdoc />
        public Task<TResult?> ExecuteStoredProcedureScalarAsync<TResult>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default)
        {
            SqlGeneratedCommand cmd = SqlQueryGenerator.Default.BuildStoredProcedure(procedureName, parameters, schema);
            return ExecuteScalarAsync<TResult>(cmd.Sql, cmd.Parameters, ct);
        }

        #endregion

        #region Hàm phụ trợ nội bộ

        private async Task<TdsExecutionResult> RunAsync(string sql, object? parameters, CancellationToken ct)
        {
            IReadOnlyList<SqlServerParameter> paramList = SqlServerParameter.FromObject(parameters);
            using PooledConnectionLease lease = await SqlServerConnectionPool.RentAsync(_options, ct).ConfigureAwait(false);
            return await lease.Connection.ExecuteParameterizedAsync(sql, paramList, ct).ConfigureAwait(false);
        }

        internal static object? ExtractScalar(TdsExecutionResult result)
        {
            if (result.ResultSets.Count == 0 || result.ResultSets[0].Rows.Count == 0 || result.ResultSets[0].Rows[0].Length == 0)
                return null;

            object? val = result.ResultSets[0].Rows[0][0];
            return val is DBNull ? null : val;
        }

        private static Dictionary<string, int> BuildColumnIndexMap(TdsResultSet rs)
        {
            var map = new Dictionary<string, int>(rs.Columns.Count, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rs.Columns.Count; i++)
            {
                if (!map.ContainsKey(rs.Columns[i].Name))
                    map[rs.Columns[i].Name] = i;
            }
            return map;
        }

        private static T MapRowToObject<T>(object[] row, Dictionary<string, int> colMap, Func<T> factory)
        {
            T obj = factory();
            if (obj is null) return obj;

            foreach (PropertyInfo prop in GetWritableProperties(obj.GetType()))
            {
                if (colMap.TryGetValue(prop.Name, out int idx))
                    SetPropertyValue(obj, prop, row[idx]);
            }
            return obj;
        }

        private static PropertyInfo[] GetWritableProperties(Type type)
        {
            return _writablePropertiesCache.GetOrAdd(type, t =>
                t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                 .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
                 .ToArray());
        }

        internal static object? ChangeTypeSafe(object? value, Type targetType)
        {
            if (value is null || value == DBNull.Value)
                return targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null
                    ? Activator.CreateInstance(targetType)
                    : null;

            Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (underlying == typeof(object) || underlying.IsInstanceOfType(value))
                return value;

            if (underlying.IsEnum)
                return value is string s ? Enum.Parse(underlying, s, ignoreCase: true) : Enum.ToObject(underlying, value);

            if (underlying == typeof(Guid))
                return value is Guid g ? g : Guid.Parse(value.ToString()!);

            if (underlying == typeof(TimeSpan))
                return value is TimeSpan ts ? ts : TimeSpan.Parse(value.ToString()!, CultureInfo.InvariantCulture);

            if (underlying == typeof(DateTimeOffset))
                return value is DateTime dt ? new DateTimeOffset(dt) : DateTimeOffset.Parse(value.ToString()!, CultureInfo.InvariantCulture);

            return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
        }

        private static void SetPropertyValue(object target, PropertyInfo prop, object? value)
        {
            if (value is null || value == DBNull.Value)
                return;

            object? converted = ChangeTypeSafe(value, prop.PropertyType);
            prop.SetValue(target, converted);
        }

        private static string EscapeSqlIdentifier(string identifier)
        {
            // Hỗ trợ định danh nhiều phần dạng dbo.MyTable -> [dbo].[MyTable], thoát dấu ']' thành ']]' chống SQL Injection
            string[] parts = identifier.Split('.');
            return string.Join(".", parts.Select(p => $"[{p.Trim().Trim('[', ']').Replace("]", "]]")}]"));
        }

        #endregion

        // Thêm mới: Giao danh sách công ty nơi gọi truyền với phạm vi đọc của request; không có request thì giữ nguyên hành vi cũ.
        private static IReadOnlyCollection<string>? ResolveTenantReadScope(IReadOnlyCollection<string>? requested)
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return requested;
            return IntersectCompanies(requested, scope.ReadCompanyIds);
        }

        // Thêm mới: Giao danh sách công ty nơi gọi truyền với phạm vi ghi của request (chỉ công ty đang làm việc).
        private static IReadOnlyCollection<string>? ResolveTenantWriteScope(IReadOnlyCollection<string>? requested)
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return requested;
            return IntersectCompanies(requested, scope.WriteCompanyIds);
        }

        // Thêm mới: Tính giao hai danh sách CompanyId, so sánh không phân biệt hoa thường.
        private static IReadOnlyCollection<string> IntersectCompanies(IReadOnlyCollection<string>? requested, IReadOnlyCollection<string> scope)
        {
            if (requested is null) return scope;
            var allowed = new HashSet<string>(scope, StringComparer.OrdinalIgnoreCase);
            return requested.Where(c => !string.IsNullOrWhiteSpace(c) && allowed.Contains(c.Trim())).ToArray();
        }

        // Thêm mới: Sao chép bộ lọc và gắn phạm vi đọc của request để không làm thay đổi đối tượng lọc mà nơi gọi đang giữ (có thể dùng lại cho cache).
        private static SqlQueryFilter? ApplyTenantReadScope(SqlQueryFilter? filter)
        {
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is null) return filter;
            if (filter is null) return new SqlQueryFilter { AllowedCompanyIds = scope.ReadCompanyIds };

            return new SqlQueryFilter
            {
                Equals = filter.Equals,
                Contains = filter.Contains,
                GreaterThanOrEqual = filter.GreaterThanOrEqual,
                LessThanOrEqual = filter.LessThanOrEqual,
                SearchKeyword = filter.SearchKeyword,
                SearchColumns = filter.SearchColumns,
                AllowedCompanyIds = IntersectCompanies(filter.AllowedCompanyIds, scope.ReadCompanyIds),
                IncludeDeleted = filter.IncludeDeleted,
                UseView = filter.UseView,
                OrderBy = filter.OrderBy,
                OrderDescending = filter.OrderDescending,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize
            };
        }
    }
}
