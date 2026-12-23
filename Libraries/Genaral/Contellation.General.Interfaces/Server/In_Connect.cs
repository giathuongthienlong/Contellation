using Contellation.General.Interfaces.Server;

namespace Contellation.General
{
    public interface In_Connect
    {
        string StringConnect { get; set; }

        In_SqlExecute? SqlExecute { get; set; }

        /// <summary>
        /// Tạo chỗi kết nối đến SQL Server dựa trên các thông tin kết nối được cung cấp.
        /// </summary>
        /// <param name="_stringConnect">
        /// Truyền một mảng chuỗi chứa các thông tin kết nối bao gồm:
        /// <para> [0] Loại kết nối: 
        ///     <br/> [0] = 0 -> kết nối local không cần tên người dùng và mật khẩu.
        ///     <br/> [0] = 1 -> kết nối remote cần tên người dùng và mật khẩu.
        /// </para>
        /// <para> [1] Tên máy chủ </para>
        /// <para> [2] Database name </para>
        /// <para> [3] Cơ sở dữ liệu </para>
        /// <para> [4] Tên người dùng và mật khẩu (nếu có) </para>
        /// </param>
        /// <returns>Chuỗi kết nối đến SQL Server</returns>
        string StringConnectSqlServer(string[] _stringConnect);
        string StringConnectSqlServer(string[] _stringConnect, bool _trustServerCertificate = false);
    }
}
