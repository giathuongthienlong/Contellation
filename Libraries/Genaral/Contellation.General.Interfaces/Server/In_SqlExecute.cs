// Thay đổi: Giữ nguyên toàn bộ 7 phương thức cũ để tương thích ngược 100%, đồng thời bổ sung các overload hỗ trợ tham số hóa
// (chống SQL Injection), CancellationToken và kiểm tra kết nối.
using System.Data;

namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Thực thi câu lệnh SQL trên SQL Server (bất đồng bộ) bằng trình điều khiển TDS 7.4 thuần .NET (0 thư viện ngoài)
    /// và trả kết quả dạng <see cref="DataTable"/>, <see cref="DataSet"/>, object, danh sách object hoặc giá trị đơn.
    /// Lấy đối tượng này qua <c>In_Connect.SqlExecute</c> sau khi gọi <c>StringConnectSqlServer</c> hoặc <c>ConnectSqlServer</c>.
    /// </summary>
    public interface In_SqlExecute
    {
        /// <summary>Chạy câu lệnh SQL (thường là SELECT) và trả kết quả dạng <see cref="DataTable"/>.</summary>
        Task<DataTable> GetDataTableAsync(string sql);

        /// <summary>Chạy câu lệnh SQL có tham số (chống SQL Injection) và trả kết quả dạng <see cref="DataTable"/>.</summary>
        Task<DataTable> GetDataTableAsync(string sql, object? parameters, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh SQL và trả kết quả dạng <see cref="DataSet"/> (nhiều bảng).</summary>
        Task<DataSet> GetDataSetTableAsync(string sql);

        /// <summary>Chạy câu lệnh SQL có tham số và trả kết quả dạng <see cref="DataSet"/>.</summary>
        Task<DataSet> GetDataSetTableAsync(string sql, object? parameters, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh SQL và ánh xạ từng dòng thành object kiểu <typeparamref name="T"/>.</summary>
        Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory);

        /// <summary>Chạy câu lệnh SQL có tham số và ánh xạ từng dòng thành object kiểu <typeparamref name="T"/>.</summary>
        Task<IList<T?>> GetDataReaderAsync<T>(string sql, Func<T> factory, object? parameters = null, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh SQL và chỉ lấy dòng đầu tiên ánh xạ sang <typeparamref name="T"/>.</summary>
        Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory);

        /// <summary>Chạy câu lệnh SQL có tham số và chỉ lấy dòng đầu tiên ánh xạ sang <typeparamref name="T"/>.</summary>
        Task<T?> GetDataReaderSingleAsync<T>(string sql, Func<T> factory, object? parameters = null, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh SQL và chuyển kết quả thành <see cref="List{T}"/>.</summary>
        Task<List<T>> GetListData<T>(string sql);

        /// <summary>Chạy câu lệnh SQL có tham số và chuyển kết quả thành <see cref="List{T}"/>.</summary>
        Task<List<T>> GetListDataAsync<T>(string sql, object? parameters = null, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh ghi dữ liệu (<c>ExecuteNonQuery</c>) hoặc lấy giá trị đơn (<c>ExecuteScalar</c>).</summary>
        Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery");

        /// <summary>Chạy câu lệnh INSERT/UPDATE/DELETE có tham số và trả về số dòng ảnh hưởng.</summary>
        Task<int> ExecuteNonQueryAsync(string sql, object? parameters = null, CancellationToken ct = default);

        /// <summary>Chạy câu lệnh SQL có tham số và trả về giá trị ô đầu tiên đã ép sang kiểu <typeparamref name="T"/>.</summary>
        Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CancellationToken ct = default);

        /// <summary>Ghi hàng loạt danh sách <paramref name="list"/> vào bảng đích trong một giao dịch an toàn.</summary>
        Task ExecBulkCopy<T>(IList<T> list, string? destinationTableName);

        /// <summary>Kiểm tra kết nối SQL Server có hoạt động hay không bằng truy vấn nhẹ <c>SELECT 1</c>.</summary>
        Task<bool> TestConnectionAsync(CancellationToken ct = default);

        /// <summary>
        /// Thêm mới: Kiểm tra kết nối và trả kèm chi tiết lỗi (kể cả giai đoạn bắt tay, cổng TCP đã dò và TLS) khi thất bại.
        /// </summary>
        Task<(bool Success, string? ErrorMessage)> TestConnectionWithDetailsAsync(CancellationToken ct = default);

        // Thêm mới: Bộ API tự sinh truy vấn SQL từ lớp hoặc interface (kèm lọc đa công ty và ánh xạ kết quả qua ObjectMapper).

        /// <summary>Tự sinh truy vấn SELECT từ metadata của lớp/interface <typeparamref name="T"/> và ánh xạ kết quả.</summary>
        Task<List<T>> SelectAsync<T>(SqlQueryFilter? filter = null, CancellationToken ct = default) where T : class, new();

        /// <summary>Tự sinh truy vấn SELECT từ <typeparamref name="TClass"/> và trả danh sách dưới dạng interface <typeparamref name="TInterface"/>.</summary>
        Task<List<TInterface>> SelectAsync<TInterface, TClass>(SqlQueryFilter? filter = null, CancellationToken ct = default) where TClass : class, TInterface, new();

        /// <summary>Tự sinh truy vấn SELECT theo khóa chính (có lọc phạm vi đa công ty) cho <typeparamref name="T"/>.</summary>
        Task<T?> SelectByIdAsync<T>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false, CancellationToken ct = default) where T : class, new();

        /// <summary>Tự sinh truy vấn SELECT theo khóa chính và trả về dưới dạng interface <typeparamref name="TInterface"/>.</summary>
        Task<TInterface?> SelectByIdAsync<TInterface, TClass>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false, CancellationToken ct = default) where TClass : class, TInterface, new();

        /// <summary>Tự sinh truy vấn SELECT COUNT(1) với cùng bộ lọc (hỗ trợ phân trang và đa công ty).</summary>
        Task<int> CountAsync<T>(SqlQueryFilter? filter = null, CancellationToken ct = default) where T : class;

        /// <summary>Tự sinh câu lệnh INSERT tham số hóa từ thực thể <paramref name="entity"/>.</summary>
        Task<int> InsertAsync<T>(T entity, CancellationToken ct = default) where T : class;

        /// <summary>Tự sinh câu lệnh INSERT và trả về khóa tự tăng (SCOPE_IDENTITY).</summary>
        Task<TKey?> InsertAndGetIdentityAsync<T, TKey>(T entity, CancellationToken ct = default) where T : class;

        /// <summary>Tự sinh câu lệnh UPDATE tham số hóa theo khóa chính (tự bảo vệ phạm vi đa công ty).</summary>
        Task<int> UpdateAsync<T>(T entity, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class;

        /// <summary>Tự sinh câu lệnh xóa mềm (IsDeleted = 1) theo khóa chính và phạm vi đa công ty.</summary>
        Task<int> SoftDeleteAsync<T>(object id, string? updatedBy = null, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class;

        /// <summary>Tự sinh câu lệnh DELETE vật lý theo khóa chính và phạm vi đa công ty.</summary>
        Task<int> HardDeleteAsync<T>(object id, IReadOnlyCollection<string>? allowedCompanyIds = null, CancellationToken ct = default) where T : class;

        /// <summary>Gọi Stored Procedure tham số hóa từ tên thủ tục và đối tượng tham số, ánh xạ kết quả sang danh sách <typeparamref name="TResult"/>.</summary>
        Task<List<TResult>> ExecuteStoredProcedureAsync<TResult>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default) where TResult : class, new();

        /// <summary>Gọi Stored Procedure tham số hóa và trả danh sách kết quả dưới dạng interface <typeparamref name="TInterface"/>.</summary>
        Task<List<TInterface>> ExecuteStoredProcedureAsync<TInterface, TClass>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default) where TClass : class, TInterface, new();

        /// <summary>Gọi Stored Procedure tham số hóa không trả bảng dữ liệu (trả số dòng ảnh hưởng).</summary>
        Task<int> ExecuteStoredProcedureNonQueryAsync(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default);

        /// <summary>Gọi Stored Procedure tham số hóa và trả giá trị đơn (scalar) đầu tiên.</summary>
        Task<TResult?> ExecuteStoredProcedureScalarAsync<TResult>(string procedureName, object? parameters = null, string schema = "dbo", CancellationToken ct = default);
    }
}
