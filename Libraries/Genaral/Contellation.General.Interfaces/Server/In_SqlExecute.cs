using System.Data;

namespace Contellation.General.Interfaces.Server
{
    public interface In_SqlExecute
    {
        /// <summary>
        /// Lấy dữ liệu từ cơ sở dữ liệu SQL Server dựa trên câu lệnh SQL và trả về kết quả dưới dạng kiểu dữ liệu T.
        /// </summary>
        /// <typeparam name="T"> Kiểu dữ liệu của kết quả trả về </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <returns> Kết quả truy vấn </returns>
        //Task<T?> GetData<T>(string sql);

        /// <summary>
        /// Lấy dữ liệu từ cơ sở dữ liệu SQL Server dựa trên câu lệnh SQL và trả về kết quả dưới dạng DataTable.
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <returns> Kết quả truy vấn </returns>
        Task<DataTable> GetDataTableAsync(string sql);

        /// <summary>
        /// Lấy dữ liệu từ cơ sở dữ liệu SQL Server dựa trên câu lệnh SQL và trả về kết quả dưới dạng DataSet.
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <returns> Kết quả truy vấn </returns>
        Task<DataSet> GetDataSetTableAsync(string sql);

        /// <summary>
        /// Lấy dữ liệu từ cơ sở dữ liệu SQL Server dựa trên câu lệnh SQL và trả về kết quả dưới dạng danh sách các đối tượng kiểu T.
        /// </summary>
        /// <typeparam name="T"> Kiểu dữ liệu của đối tượng cần tạo </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <param name="factory"> Hàm tạo đối tượng kiểu T </param>
        /// <returns> Danh sách các đối tượng kiểu T </returns>
        Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory);

        Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory);

        /// <summary>
        /// Lấy dữ liệu từ cơ sở dữ liệu SQL Server dựa trên câu lệnh SQL và trả về kết quả dưới dạng danh sách các đối tượng kiểu T.
        /// </summary>
        /// <typeparam name="T"> Kiểu dữ liệu của đối tượng cần tạo </typeparam>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <returns> Danh sách các đối tượng kiểu T </returns>
        Task<List<T>> GetListData<T>(string sql);

        /// <summary>
        /// Thực thi câu lệnh SQL và trả về kết quả dựa trên loại thực thi được chỉ định (ExecuteNonQuery hoặc ExecuteScalar).
        /// </summary>
        /// <param name="sql"> Câu lệnh SQL cần thực thi </param>
        /// <param name="type"> Loại thực thi (ExecuteNonQuery hoặc ExecuteScalar) </param>
        /// <returns> Kết quả thực thi </returns>
        Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery");

        /// <summary>
        /// Thực hiện sao chép hàng loạt dữ liệu từ danh sách đối tượng sang bảng đích trong cơ sở dữ liệu.
        /// </summary>
        /// <typeparam name="T"> Kiểu dữ liệu của đối tượng trong danh sách </typeparam>
        /// <param name="list"> Danh sách đối tượng cần sao chép </param>
        /// <param name="destinationTableName"> Tên bảng đích trong cơ sở dữ liệu </param>
        /// <returns> Kết quả thực thi </returns>
        Task ExecBulkCopy<T>(IList<T> list, string destinationTableName);
    }
}
