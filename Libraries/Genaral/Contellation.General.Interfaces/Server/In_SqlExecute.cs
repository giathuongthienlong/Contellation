using System.Data;

namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Thực thi câu lệnh SQL trên SQL Server (bất đồng bộ) và trả kết quả dạng <see cref="DataTable"/>, <see cref="DataSet"/>,
    /// object, danh sách object hoặc một giá trị đơn. Lấy đối tượng này qua <c>In_Connect.SqlExecute</c>
    /// sau khi đã gọi <c>StringConnectSqlServer</c>.
    /// </summary>
    /// <remarks>
    /// Mỗi lần gọi mở một kết nối mới và đóng ngay khi xong. Lỗi SQL (<c>SqlException</c>) được ném ra cho nơi gọi xử lý.
    /// Câu lệnh SQL thường được dựng bằng <c>QuerySQLServer</c> (BuildSelect, BuildInsert, BuildUpdate, ...).
    /// </remarks>
    /// <example>
    /// <code>
    /// var db = connect.SqlExecute!;
    /// string sql = QuerySQLServer.BuildSelect(new En_DA { Status = 1 });
    /// DataTable dt = await db.GetDataTableAsync(sql);
    /// </code>
    /// </example>
    public interface In_SqlExecute
    {
        /// <summary>
        /// Chạy câu lệnh SQL (thường là SELECT) và trả kết quả dạng <see cref="DataTable"/> (bảng đầu tiên nếu câu lệnh trả nhiều bảng).
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> <see cref="DataTable"/> chứa kết quả; rỗng (không có dòng) nếu truy vấn không trả dữ liệu. </returns>
        /// <example>
        /// <code>
        /// DataTable dt = await db.GetDataTableAsync("SELECT * FROM [DA] WHERE [Status] = 1");
        /// foreach (DataRow row in dt.Rows) Console.WriteLine(row["CO_DACode"]);
        /// </code>
        /// </example>
        Task<DataTable> GetDataTableAsync(string sql);

        /// <summary>
        /// Chạy câu lệnh SQL và trả kết quả dạng <see cref="DataSet"/>, dùng khi câu lệnh trả về nhiều bảng
        /// (ví dụ nhiều câu SELECT cách nhau bằng dấu <c>;</c> hoặc một stored procedure).
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> <see cref="DataSet"/> chứa các bảng kết quả theo đúng thứ tự trả về. </returns>
        /// <example>
        /// <code>
        /// DataSet ds = await db.GetDataSetTableAsync("SELECT * FROM [DA]; SELECT * FROM [Users]");
        /// DataTable da = ds.Tables[0];
        /// DataTable users = ds.Tables[1];
        /// </code>
        /// </example>
        Task<DataSet> GetDataSetTableAsync(string sql);

        /// <summary>
        /// Chạy câu lệnh SQL bằng DataReader và chuyển từng dòng thành một object kiểu <typeparamref name="T"/>.
        /// Cột được khớp với property theo tên (không phân biệt hoa thường); cột có giá trị NULL thì property giữ nguyên giá trị
        /// mặc định mà <paramref name="factory"/> tạo ra.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trả về (có thể là interface, miễn là <paramref name="factory"/> tạo ra một lớp cụ thể). </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="factory"> Hàm tạo một object mới cho mỗi dòng, ví dụ <c>() =&gt; new En_DA()</c>. </param>
        /// <returns> Danh sách object, mỗi dòng kết quả một phần tử; danh sách rỗng nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// IList&lt;En_DA?&gt; list = await db.GetDataReader(sql, () =&gt; new En_DA());
        /// </code>
        /// </example>
        Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory);

        /// <summary>
        /// Giống <see cref="GetDataReader{T}"/> nhưng chỉ lấy dòng đầu tiên của kết quả.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trả về. </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="factory"> Hàm tạo object mới, ví dụ <c>() =&gt; new En_DA()</c>. </param>
        /// <returns> Object được map từ dòng đầu tiên; <c>default</c> (null với kiểu tham chiếu) nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// En_DA? one = await db.GetDataReaderSingle(sql, () =&gt; new En_DA());
        /// if (one == null) { /* không tìm thấy */ }
        /// </code>
        /// </example>
        Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory);

        /// <summary>
        /// Chạy câu lệnh SQL và chuyển mỗi dòng kết quả thành một object kiểu <typeparamref name="T"/>
        /// (đi qua <see cref="DataTable"/>, cột khớp với property theo tên, không phân biệt hoa thường).
        /// </summary>
        /// <typeparam name="T"> Kiểu lớp cụ thể có constructor không tham số (không dùng interface hoặc lớp abstract). </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <returns> Danh sách object kiểu <typeparamref name="T"/>; danh sách rỗng nếu không có dòng nào. </returns>
        /// <example>
        /// <code>
        /// List&lt;En_DA&gt; all = await db.GetListData&lt;En_DA&gt;(sql);
        /// </code>
        /// </example>
        Task<List<T>> GetListData<T>(string sql);

        /// <summary>
        /// Thực thi câu lệnh SQL theo loại được chỉ định: <c>"ExecuteNonQuery"</c> (INSERT / UPDATE / DELETE, mặc định)
        /// hoặc <c>"ExecuteScalar"</c> (lấy một giá trị đơn).
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi. </param>
        /// <param name="type"> <c>"ExecuteNonQuery"</c> hoặc <c>"ExecuteScalar"</c> (không phân biệt hoa thường). </param>
        /// <returns>
        /// <c>ExecuteNonQuery</c>: số dòng bị ảnh hưởng (<see cref="int"/> được box thành object).
        /// <c>ExecuteScalar</c>: giá trị ở dòng đầu, cột đầu; trả về <see cref="DBNull.Value"/> nếu không có dòng hoặc giá trị là NULL.
        /// </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="type"/> không phải hai giá trị hợp lệ ở trên. </exception>
        /// <example>
        /// <code>
        /// int rows = (int)await db.ExecuteData(QuerySQLServer.BuildUpdate(entity, "CO_DACode"));
        /// object count = await db.ExecuteData("SELECT COUNT(*) FROM [DA]", "ExecuteScalar");
        /// int total = count is DBNull ? 0 : Convert.ToInt32(count);
        /// </code>
        /// </example>
        Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery");

        /// <summary>
        /// Chèn hàng loạt một danh sách object vào bảng đích bằng <c>SqlBulkCopy</c>. Mỗi property public của <typeparamref name="T"/>
        /// được ghép với cột cùng tên trong bảng (theo tên, không theo thứ tự), nên mọi property public phải có cột tương ứng.
        /// </summary>
        /// <typeparam name="T"> Kiểu của object trong danh sách. </typeparam>
        /// <param name="list"> Danh sách object cần chèn; null hoặc rỗng thì không làm gì. </param>
        /// <param name="destinationTableName">
        /// Tên bảng đích (có thể kèm schema, ví dụ <c>"dbo.DA"</c>). Null hoặc trống thì lấy theo tên kiểu <typeparamref name="T"/>
        /// và bỏ tiền tố <c>In_</c> / <c>En_</c> (xem <c>QuerySQLServer.GetTableName</c>), ví dụ <c>En_DA</c> thành <c>DA</c>.
        /// </param>
        /// <returns> Task hoàn thành khi đã ghi xong dữ liệu. </returns>
        /// <example>
        /// <code>
        /// await db.ExecBulkCopy(listEntities, "DA");
        /// await db.ExecBulkCopy(listEntities, null);   // tên bảng tự lấy từ tên kiểu
        /// </code>
        /// </example>
        Task ExecBulkCopy<T>(IList<T> list, string? destinationTableName);
    }
}
