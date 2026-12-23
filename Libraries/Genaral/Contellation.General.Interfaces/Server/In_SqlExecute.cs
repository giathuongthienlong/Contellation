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
    }
}
