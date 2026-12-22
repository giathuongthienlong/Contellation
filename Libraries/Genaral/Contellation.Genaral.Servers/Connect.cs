// Thay đổi: Cải thiện Connect.cs — sửa lỗi IndexOutOfRangeException khi mảng rỗng, thoát giá trị chống tiêm chuỗi kết nối,
// mặc định bật TLS (Encrypt=True;TrustServerCertificate=False) và bổ sung hàm cấu hình bằng SqlServerOptions có kiểu mạnh.
using Contellation.Genaral.Servers.Tds;
using Contellation.General;
using Contellation.General.Interfaces.Server;

namespace Contellation.Genaral.Servers
{
    /// <summary>
    /// Quản lý chuỗi kết nối và khởi tạo đối tượng <see cref="In_SqlExecute"/> tới SQL Server (thuần .NET, 0 thư viện ngoài).
    /// </summary>
    public class Connect : OnChanged, In_Connect
    {
        // Thay đổi: Đổi tên biến private sang _camelCase theo quy tắc đặt tên CODING_CONVENTIONS.md.
        private string _stringConnect = string.Empty;

        /// <summary>Chuỗi kết nối SQL Server hiện tại.</summary>
        public string StringConnect
        {
            get => _stringConnect;
            set => SetProperty(ref _stringConnect, value);
        }

        // Thay đổi: Đổi tên biến private sang _camelCase theo quy tắc đặt tên CODING_CONVENTIONS.md.
        private In_SqlExecute? _sqlExecute;

        /// <summary>Đối tượng thực thi truy vấn SQL Server.</summary>
        public In_SqlExecute? SqlExecute
        {
            get => _sqlExecute;
            set => SetProperty(ref _sqlExecute, value);
        }

        public Connect() { }

        /// <summary>
        /// Tạo chuỗi kết nối SQL Server từ mảng tham số và khởi tạo <see cref="SqlExecute"/>.
        /// </summary>
        /// <param name="stringConnect">
        /// <para>[0] Loại xác thực: <c>"0"</c> (Trusted_Connection) hoặc <c>"1"</c> (SQL Auth: User ID + Password).</para>
        /// <para>[1] Máy chủ (Server, có thể kèm cổng <c>host,1433</c> hoặc <c>host\SQLEXPRESS</c>).</para>
        /// <para>[2] Tên cơ sở dữ liệu (Database).</para>
        /// <para>[3] Tên đăng nhập (khi [0] = "1").</para>
        /// <para>[4] Mật khẩu (khi [0] = "1").</para>
        /// </param>
        /// <returns>Chuỗi kết nối đã được tạo và thoát ký tự an toàn.</returns>
        public string StringConnectSqlServer(string[] stringConnect)
        {
            // Sửa lỗi: Kiểm tra null/rỗng trước khi truy cập chỉ mục [0] để tránh IndexOutOfRangeException (lỗi đã ghi nhận ở ReadMe).
            if (stringConnect is null || stringConnect.Length == 0)
            {
                StringConnect = string.Empty;
                SqlExecute = null;
                return string.Empty;
            }

            if (stringConnect[0] == "0" && stringConnect.Length >= 3)
            {
                string server = SqlServerOptions.EscapeConnectionValue(stringConnect[1]);
                string db = SqlServerOptions.EscapeConnectionValue(stringConnect[2]);
                StringConnect = $"Server={server};Database={db};Trusted_Connection=True;Encrypt=True;TrustServerCertificate=False";
                SqlExecute = new SqlExecute(StringConnect);
            }
            else if (stringConnect[0] == "1" && stringConnect.Length >= 5)
            {
                string server = SqlServerOptions.EscapeConnectionValue(stringConnect[1]);
                string db = SqlServerOptions.EscapeConnectionValue(stringConnect[2]);
                string user = SqlServerOptions.EscapeConnectionValue(stringConnect[3]);
                string password = SqlServerOptions.EscapeConnectionValue(stringConnect[4]);
                StringConnect = $"Server={server};Database={db};User ID={user};Password={password};Encrypt=True;TrustServerCertificate=False";
                SqlExecute = new SqlExecute(StringConnect);
            }
            else
            {
                // Bảo mật: Không khởi tạo SqlExecute khi thông tin kết nối không hợp lệ thay vì truyền chuỗi lỗi vào parser.
                StringConnect = string.Empty;
                SqlExecute = null;
                return "Unable to determine the data connection type.";
            }

            return StringConnect;
        }

        /// <summary>
        /// Thêm mới: Cấu hình kết nối SQL Server bằng đối tượng <see cref="SqlServerOptions"/> có kiểu mạnh (khuyến nghị).
        /// Cho phép tùy chỉnh chi tiết TLS, CertificateThumbprint, Pooling, Timeout mà không lo lỗi cú pháp chuỗi.
        /// </summary>
        public In_SqlExecute ConnectSqlServer(SqlServerOptions options)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));
            StringConnect = options.ToConnectionString();
            SqlExecute = new SqlExecute(options);
            return SqlExecute;
        }

        /// <summary>
        /// Thêm mới: Cấu hình kết nối SQL Server trực tiếp bằng chuỗi kết nối chuẩn.
        /// </summary>
        public In_SqlExecute ConnectSqlServer(string connectionString)
        {
            SqlServerOptions options = SqlServerOptions.Parse(connectionString);
            return ConnectSqlServer(options);
        }
    }
}
