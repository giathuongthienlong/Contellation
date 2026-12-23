// Thêm mới: Quản lý 2 kết nối CSDL [HRM] và [UserManagement] qua Contellation.Genaral.Servers (thuần .NET, 0 thư viện ngoài)
// cùng bộ chuyển đổi DataRow an toàn (HrmDataMapper) cho toàn bộ tầng DAL.
using System.Data;
using Contellation.Genaral.Servers;
using DTO.HRM;

namespace DAL.HRM
{
    /// <summary>
    /// Giao diện cung cấp đối tượng thực thi SQL tham số hóa tới 2 CSDL [HRM] và [UserManagement].
    /// </summary>
    public interface In_HrmDbContext
    {
        SqlExecute HrmDb { get; }
        SqlExecute UserManagementDb { get; }
    }

    /// <summary>
    /// Khởi tạo và quản lý cặp <see cref="SqlExecute"/> cho [HRM] và [UserManagement] từ <see cref="HrmDatabaseOptions"/>.
    /// </summary>
    public sealed class HrmDbContext : In_HrmDbContext
    {
        private readonly SqlExecute _hrmDb;
        private readonly SqlExecute _userManagementDb;

        public HrmDbContext(HrmDatabaseOptions options)
        {
            if (options is null) throw new ArgumentNullException(nameof(options));
            _hrmDb = new SqlExecute(BuildConnectionString(options, options.HrmDatabase));
            _userManagementDb = new SqlExecute(BuildConnectionString(options, options.UserManagementDatabase));
        }

        public SqlExecute HrmDb => _hrmDb;
        public SqlExecute UserManagementDb => _userManagementDb;

        private static string BuildConnectionString(HrmDatabaseOptions options, string database)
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
                parts.Add($"User Id={options.UserName ?? string.Empty}");
                parts.Add($"Password={options.Password ?? string.Empty}");
            }

            return string.Join(";", parts);
        }
    }

    /// <summary>
    /// Hỗ trợ đọc cột từ <see cref="DataRow"/> an toàn với DBNull, tránh lỗi ép kiểu runtime.
    /// </summary>
    internal static class HrmDataMapper
    {
        public static string GetString(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToString(row[col]) ?? string.Empty : string.Empty;

        public static string? GetNullableString(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToString(row[col]) : null;

        public static int GetInt(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToInt32(row[col]) : 0;

        public static long GetLong(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToInt64(row[col]) : 0L;

        public static long? GetNullableLong(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToInt64(row[col]) : null;

        public static short GetShort(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToInt16(row[col]) : (short)0;

        public static byte GetByte(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToByte(row[col]) : (byte)0;

        public static byte? GetNullableByte(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToByte(row[col]) : null;

        public static bool GetBool(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value && Convert.ToBoolean(row[col]);

        public static bool? GetNullableBool(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToBoolean(row[col]) : null;

        public static decimal GetDecimal(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToDecimal(row[col]) : 0m;

        public static decimal? GetNullableDecimal(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToDecimal(row[col]) : null;

        public static DateTime GetDateTime(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToDateTime(row[col]) : DateTime.MinValue;

        public static DateTime? GetNullableDateTime(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Convert.ToDateTime(row[col]) : null;

        public static TimeSpan GetTimeSpan(DataRow row, string col)
        {
            if (!row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return TimeSpan.Zero;
            return row[col] is TimeSpan ts ? ts : TimeSpan.Parse(Convert.ToString(row[col]) ?? "00:00:00");
        }

        public static Guid GetGuid(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Guid.Parse(Convert.ToString(row[col])!) : Guid.Empty;

        public static Guid? GetNullableGuid(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? Guid.Parse(Convert.ToString(row[col])!) : null;

        public static byte[] GetBytes(DataRow row, string col)
            => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? (byte[])row[col] : Array.Empty<byte>();
    }
}
