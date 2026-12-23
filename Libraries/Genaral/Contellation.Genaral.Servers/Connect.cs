// Thay đổi: Bổ sung overload StringConnectSqlServer(..., bool trustServerCertificate) và hàm ConnectSqlServerWindowsAuth
// giúp kết nối nhanh bằng Windows Authentication (SSPI) và chứng chỉ tự ký trên máy local/LAN.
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
        private string _stringConnect = string.Empty;

        /// <summary>Chuỗi kết nối SQL Server hiện tại.</summary>
        public string StringConnect
        {
            get => _stringConnect;
            set => SetProperty(ref _stringConnect, value);
        }

        private In_SqlExecute? _sqlExecute;

        /// <summary>Đối tượng thực thi truy vấn SQL Server.</summary>
        public In_SqlExecute? SqlExecute
        {
            get => _sqlExecute;
            set => SetProperty(ref _sqlExecute, value);
        }

        public Connect() { }

        /// <summary>
        /// Tạo chuỗi kết nối SQL Server từ mảng tham số và khởi tạo <see cref="SqlExecute"/> (mặc định xác thực chứng chỉ TLS).
        /// </summary>
        public string StringConnectSqlServer(string[] stringConnect) =>
            StringConnectSqlServer(stringConnect, trustServerCertificate: false);

        /// <summary>
        /// Thêm mới: Tạo chuỗi kết nối SQL Server từ mảng tham số với tùy chọn <paramref name="trustServerCertificate"/>
        /// cho máy chủ local/LAN dùng chứng chỉ tự ký.
        /// </summary>
        /// <param name="stringConnect">
        /// <para>[0] Loại xác thực: <c>"0"</c> (Windows Authentication / Trusted_Connection) hoặc <c>"1"</c> (SQL Auth: User ID + Password).</para>
        /// <para>[1] Máy chủ (Server, hỗ trợ <c>.</c>, <c>(local)</c>, <c>.\SQLEXPRESS</c>, <c>host,1433</c>).</para>
        /// <para>[2] Tên cơ sở dữ liệu (Database).</para>
        /// <para>[3] Tên đăng nhập (khi [0] = "1").</para>
        /// <para>[4] Mật khẩu (khi [0] = "1").</para>
        /// </param>
        /// <param name="trustServerCertificate">Đặt <c>true</c> nếu máy chủ dùng chứng chỉ tự ký.</param>
        public string StringConnectSqlServer(string[] stringConnect, bool trustServerCertificate)
        {
            if (stringConnect is null || stringConnect.Length == 0)
            {
                StringConnect = string.Empty;
                SqlExecute = null;
                return string.Empty;
            }

            string trustFlag = trustServerCertificate ? "True" : "False";

            if (stringConnect[0] == "0" && stringConnect.Length >= 3)
            {
                string server = SqlServerOptions.EscapeConnectionValue(stringConnect[1]);
                string db = SqlServerOptions.EscapeConnectionValue(stringConnect[2]);
                StringConnect = $"Server={server};Database={db};Trusted_Connection=True;Encrypt=True;TrustServerCertificate={trustFlag}";
                SqlExecute = new SqlExecute(StringConnect);
            }
            else if (stringConnect[0] == "1" && stringConnect.Length >= 5)
            {
                string server = SqlServerOptions.EscapeConnectionValue(stringConnect[1]);
                string db = SqlServerOptions.EscapeConnectionValue(stringConnect[2]);
                string user = SqlServerOptions.EscapeConnectionValue(stringConnect[3]);
                string password = SqlServerOptions.EscapeConnectionValue(stringConnect[4]);
                StringConnect = $"Server={server};Database={db};User ID={user};Password={password};Encrypt=True;TrustServerCertificate={trustFlag}";
                SqlExecute = new SqlExecute(StringConnect);
            }
            else
            {
                StringConnect = string.Empty;
                SqlExecute = null;
                return "Unable to determine the data connection type.";
            }

            return StringConnect;
        }

        /// <summary>
        /// Thêm mới: Kết nối nhanh tới SQL Server trên Windows bằng Windows Authentication (tài khoản Windows hiện tại qua SSPI).
        /// </summary>
        public In_SqlExecute ConnectSqlServerWindowsAuth(string server, string database, bool trustServerCertificate = false)
        {
            return ConnectSqlServer(new SqlServerOptions
            {
                Host = server,
                Database = database,
                IntegratedSecurity = true,
                Encrypt = SqlEncryptMode.Mandatory,
                TrustServerCertificate = trustServerCertificate
            });
        }

        /// <summary>Cấu hình kết nối SQL Server bằng đối tượng <see cref="SqlServerOptions"/> có kiểu mạnh (khuyến nghị).</summary>
        public In_SqlExecute ConnectSqlServer(SqlServerOptions options)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));
            StringConnect = options.ToConnectionString();
            SqlExecute = new SqlExecute(options);
            return SqlExecute;
        }

        /// <summary>Cấu hình kết nối SQL Server trực tiếp bằng chuỗi kết nối chuẩn.</summary>
        public In_SqlExecute ConnectSqlServer(string connectionString)
        {
            SqlServerOptions options = SqlServerOptions.Parse(connectionString);
            return ConnectSqlServer(options);
        }
    }
}
