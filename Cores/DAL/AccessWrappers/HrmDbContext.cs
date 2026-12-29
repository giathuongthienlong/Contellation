// Thay đổi: Tách HrmDataMapper sang file riêng để tuân thủ quy tắc mỗi file một kiểu dữ liệu.
// Thêm mới: Quản lý 2 kết nối CSDL [HRM] và [UserManagement] qua Contellation.Genaral.Servers (thuần .NET, 0 thư viện ngoài)
// cùng bộ chuyển đổi DataRow an toàn (HrmDataMapper) cho toàn bộ tầng DAL.
using Contellation.Genaral.Servers;
using DAL.Interfaces;
using DTO.Configs;
using DTO.HRM;
using DTO.Interfaces;
using System.Data;

namespace DAL.AccessWrappers
{
    /// <summary>
    /// Khởi tạo và quản lý cặp <see cref="SqlExecute"/> cho [HRM] và [UserManagement] từ <see cref="HrmDatabaseOptions"/>.
    /// </summary>
    public sealed class HrmDbContext : In_HrmDbContext
    {
        private readonly SqlExecute _hrmDb;
        private readonly SqlExecute _userManagementDb;

        //public HrmDbContext(HrmDatabaseOptions options)
        public HrmDbContext(In_DatabaseOptions options)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));
            _hrmDb = new SqlExecute(BuildConnectionString(options, options.HrmDatabase));
            _userManagementDb = new SqlExecute(BuildConnectionString(options, options.UserManagementDatabase));
        }

        public SqlExecute HrmDb => _hrmDb;
        public SqlExecute UserManagementDb => _userManagementDb;

        //private static string BuildConnectionString(HrmDatabaseOptions options, string database)
        private static string BuildConnectionString(In_DatabaseOptions options, string database)
        {
            List<string> parts = new()
            {
                $"Server={options.Server}",
                $"Database={database}",
                $"Encrypt={(options.Encrypt ? "True" : "False")}",
                $"TrustServerCertificate={(options.TrustServerCertificate ? "True" : "False")}",
                $"Connect Timeout={Math.Max(5, options.ConnectTimeoutSeconds)}",
                $"Command Timeout={Math.Max(5, options.CommandTimeoutSeconds)}"
            };

            if (options.UseWindowsAuthentication)
            {
                parts.Add("Integrated Security=True");
            }
            else
            {
                parts.Add($"User Id={options.UsernameOrEmail ?? string.Empty}");
                parts.Add($"Password={options.Password ?? string.Empty}");
            }

            return string.Join(";", parts);
        }
    }
}
