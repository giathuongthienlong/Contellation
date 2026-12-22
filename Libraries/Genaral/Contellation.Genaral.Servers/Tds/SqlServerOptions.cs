// Thêm mới: Cấu hình kết nối SQL Server có kiểu mạnh và bộ phân tích chuỗi kết nối an toàn
// (không để lộ mật khẩu, mặc định bật mã hóa TLS và xác thực chứng chỉ).
using System.Globalization;
using System.Text;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Chế độ mã hóa TLS khi kết nối tới SQL Server.
    /// </summary>
    public enum SqlEncryptMode
    {
        /// <summary>
        /// Tùy chọn: chỉ mã hóa gói đăng nhập nếu máy chủ hỗ trợ chứng chỉ; không khuyến nghị cho môi trường sản xuất.
        /// </summary>
        Optional = 0,

        /// <summary>
        /// Bắt buộc (mặc định): mã hóa TLS toàn bộ phiên làm việc; từ chối kết nối nếu máy chủ không hỗ trợ mã hóa.
        /// </summary>
        Mandatory = 1
    }

    /// <summary>
    /// Cấu hình kết nối tới SQL Server cho trình điều khiển TDS 7.4 thuần .NET (không dùng thư viện ngoài).
    /// </summary>
    public sealed class SqlServerOptions
    {
        // Thêm mới: Các hằng số giới hạn mặc định nhằm chống treo kết nối và chống tràn bộ nhớ (DoS/OOM).
        public const int DefaultPort = 1433;
        public const int DefaultConnectTimeoutSeconds = 15;
        public const int DefaultCommandTimeoutSeconds = 30;
        public const int DefaultPacketSize = 4096;
        public const int MinPacketSize = 512;
        public const int MaxPacketSize = 32767;
        public const int DefaultMaxPoolSize = 100;
        public const int DefaultIdleTimeoutSeconds = 300;
        public const int DefaultMaxResponseBytes = 64 * 1024 * 1024; // 64 MB

        /// <summary>Địa chỉ máy chủ (hostname hoặc IP), ví dụ <c>localhost</c> hoặc <c>192.168.1.10</c>.</summary>
        public string Host { get; set; } = "localhost";

        /// <summary>Cổng TCP của SQL Server (mặc định 1433). Nếu có <see cref="InstanceName"/> và cổng không chỉ định rõ, sẽ dò qua SQL Browser UDP 1434.</summary>
        public int Port { get; set; } = DefaultPort;

        /// <summary>Đánh dấu người dùng đã chỉ định cổng tường minh (không cần dò SQL Browser).</summary>
        public bool HasExplicitPort { get; set; }

        /// <summary>Tên instance SQL Server (nếu dùng dạng <c>host\SQLEXPRESS</c>).</summary>
        public string? InstanceName { get; set; }

        /// <summary>Tên cơ sở dữ liệu ban đầu.</summary>
        public string Database { get; set; } = string.Empty;

        /// <summary>Tên đăng nhập SQL Server (SQL Authentication).</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Mật khẩu SQL Server. Không bao giờ được in ra trong <see cref="ToString"/>.</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Đánh dấu chuỗi kết nối yêu cầu Windows Authentication (<c>Trusted_Connection=true</c>).
        /// Trình điều khiển thuần .NET đa nền tảng ưu tiên SQL Authentication qua TLS; nếu bật cờ này sẽ báo lỗi hướng dẫn rõ ràng thay vì âm thầm bỏ qua.
        /// </summary>
        public bool IntegratedSecurity { get; set; }

        /// <summary>Chế độ mã hóa TLS (mặc định <see cref="SqlEncryptMode.Mandatory"/> để đảm bảo bảo mật).</summary>
        public SqlEncryptMode Encrypt { get; set; } = SqlEncryptMode.Mandatory;

        /// <summary>
        /// Bỏ qua kiểm tra chuỗi chứng chỉ X.509 của máy chủ (mặc định <c>false</c> để tránh tấn công MITM).
        /// Chỉ nên bật trong mạng nội bộ/phát triển với chứng chỉ tự ký, hoặc ưu tiên dùng <see cref="CertificateThumbprint"/>.
        /// </summary>
        public bool TrustServerCertificate { get; set; }

        /// <summary>
        /// Dấu vân tay SHA-256 (hoặc SHA-1) dạng hex của chứng chỉ máy chủ được ghim (certificate pinning).
        /// An toàn hơn nhiều so với <see cref="TrustServerCertificate"/> khi máy chủ dùng chứng chỉ tự ký.
        /// </summary>
        public string? CertificateThumbprint { get; set; }

        /// <summary>Thời gian chờ mở kết nối (giây), mặc định 15 giây.</summary>
        public int ConnectTimeoutSeconds { get; set; } = DefaultConnectTimeoutSeconds;

        /// <summary>Thời gian chờ thực thi mỗi lệnh SQL (giây), mặc định 30 giây. Đặt 0 để không giới hạn.</summary>
        public int CommandTimeoutSeconds { get; set; } = DefaultCommandTimeoutSeconds;

        /// <summary>Kích thước gói TDS (512..32767 byte), mặc định 4096.</summary>
        public int PacketSize { get; set; } = DefaultPacketSize;

        /// <summary>Bật tái sử dụng kết nối (connection pooling), mặc định <c>true</c>.</summary>
        public bool Pooling { get; set; } = true;

        /// <summary>Số kết nối tối đa trong mỗi pool, mặc định 100.</summary>
        public int MaxPoolSize { get; set; } = DefaultMaxPoolSize;

        /// <summary>Thời gian tối đa một kết nối rảnh được giữ trong pool (giây), mặc định 300 giây.</summary>
        public int IdleTimeoutSeconds { get; set; } = DefaultIdleTimeoutSeconds;

        /// <summary>Tên ứng dụng gửi trong gói LOGIN7 để tiện theo dõi trên SQL Server Profiler/DMV.</summary>
        public string ApplicationName { get; set; } = "Contellation.Genaral.Servers";

        /// <summary>Giới hạn dung lượng phản hồi tối đa cho một lệnh (byte) để chống tấn công tràn bộ nhớ (OOM), mặc định 64 MB.</summary>
        public int MaxResponseBytes { get; set; } = DefaultMaxResponseBytes;

        /// <summary>
        /// Kiểm tra tính hợp lệ của toàn bộ cấu hình trước khi mở kết nối.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Host))
                throw new ArgumentException("Địa chỉ máy chủ SQL Server (Host/Server) không được để trống.", nameof(Host));

            if (Port is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(Port), "Cổng TCP phải nằm trong khoảng 1..65535.");

            if (ConnectTimeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(ConnectTimeoutSeconds), "ConnectTimeoutSeconds phải lớn hơn 0.");

            if (CommandTimeoutSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(CommandTimeoutSeconds), "CommandTimeoutSeconds không được âm.");

            if (PacketSize is < MinPacketSize or > MaxPacketSize)
                throw new ArgumentOutOfRangeException(nameof(PacketSize), $"PacketSize phải nằm trong khoảng {MinPacketSize}..{MaxPacketSize}.");

            if (MaxPoolSize < 1)
                throw new ArgumentOutOfRangeException(nameof(MaxPoolSize), "MaxPoolSize phải >= 1.");

            if (MaxResponseBytes < 64 * 1024)
                throw new ArgumentOutOfRangeException(nameof(MaxResponseBytes), "MaxResponseBytes phải >= 64 KB.");

            if (IntegratedSecurity)
            {
                throw new NotSupportedException(
                    "Trình điều khiển TDS thuần .NET không dùng thư viện ngoài hiện hỗ trợ SQL Authentication (User ID + Password qua TLS). " +
                    "Với Trusted_Connection/Integrated Security, hãy cấp tài khoản SQL Auth để chạy an toàn trên mọi nền tảng.");
            }

            if (string.IsNullOrWhiteSpace(UserId))
                throw new ArgumentException("Thiếu tên đăng nhập SQL Server (User ID).", nameof(UserId));
        }

        /// <summary>
        /// Phân tích chuỗi kết nối SQL Server chuẩn thành <see cref="SqlServerOptions"/>.
        /// Hỗ trợ các từ khóa phổ biến: Server/Data Source, Database/Initial Catalog, User ID/UID, Password/PWD,
        /// Trusted_Connection/Integrated Security, Encrypt, TrustServerCertificate, CertificateThumbprint,
        /// Connect Timeout, Command Timeout, Pooling, Max Pool Size, Packet Size, Application Name.
        /// </summary>
        public static SqlServerOptions Parse(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Chuỗi kết nối SQL Server không được để trống.", nameof(connectionString));

            var options = new SqlServerOptions();

            foreach (var (rawKey, rawValue) in SplitConnectionStringPairs(connectionString))
            {
                string key = rawKey.Trim().ToLowerInvariant();
                string value = rawValue.Trim();

                switch (key)
                {
                    case "server":
                    case "data source":
                    case "address":
                    case "addr":
                    case "network address":
                        ParseDataSource(value, options);
                        break;

                    case "database":
                    case "initial catalog":
                        options.Database = value;
                        break;

                    case "user id":
                    case "uid":
                    case "user":
                        options.UserId = value;
                        break;

                    case "password":
                    case "pwd":
                        options.Password = value;
                        break;

                    case "trusted_connection":
                    case "integrated security":
                        options.IntegratedSecurity = ParseBool(value, isSspiAllowed: true);
                        break;

                    case "encrypt":
                        options.Encrypt = ParseEncryptMode(value);
                        break;

                    case "trustservercertificate":
                    case "trust server certificate":
                        options.TrustServerCertificate = ParseBool(value);
                        break;

                    case "certificatethumbprint":
                    case "certificate thumbprint":
                        options.CertificateThumbprint = NormalizeThumbprint(value);
                        break;

                    case "connect timeout":
                    case "connection timeout":
                    case "timeout":
                        options.ConnectTimeoutSeconds = ParsePositiveInt(value, key);
                        break;

                    case "command timeout":
                    case "default command timeout":
                        options.CommandTimeoutSeconds = ParseNonNegativeInt(value, key);
                        break;

                    case "packet size":
                        options.PacketSize = ParsePositiveInt(value, key);
                        break;

                    case "pooling":
                        options.Pooling = ParseBool(value);
                        break;

                    case "max pool size":
                        options.MaxPoolSize = ParsePositiveInt(value, key);
                        break;

                    case "connection lifetime":
                    case "idle timeout":
                        options.IdleTimeoutSeconds = ParsePositiveInt(value, key);
                        break;

                    case "application name":
                    case "app":
                        if (!string.IsNullOrEmpty(value))
                            options.ApplicationName = value;
                        break;

                    case "max response bytes":
                        options.MaxResponseBytes = ParsePositiveInt(value, key);
                        break;

                    // Các từ khóa phổ biến khác không ảnh hưởng hành vi cốt lõi được bỏ qua an toàn.
                    case "multipleactiveresultsets":
                    case "persist security info":
                    case "min pool size":
                    case "applicationintent":
                        break;

                    default:
                        throw new ArgumentException($"Từ khóa chuỗi kết nối không được hỗ trợ: '{rawKey}'.", nameof(connectionString));
                }
            }

            return options;
        }

        /// <summary>
        /// Tạo chuỗi kết nối chuẩn từ cấu hình hiện tại (có thoát ký tự <c>;</c>, <c>'</c>, <c>"</c> để chống tiêm chuỗi kết nối).
        /// </summary>
        public string ToConnectionString()
        {
            var sb = new StringBuilder();
            string serverPart = string.IsNullOrEmpty(InstanceName)
                ? (HasExplicitPort || Port != DefaultPort ? $"{Host},{Port}" : Host)
                : (HasExplicitPort ? $"{Host}\\{InstanceName},{Port}" : $"{Host}\\{InstanceName}");

            AppendPair(sb, "Server", serverPart);
            if (!string.IsNullOrEmpty(Database)) AppendPair(sb, "Database", Database);
            if (IntegratedSecurity)
            {
                AppendPair(sb, "Trusted_Connection", "True");
            }
            else
            {
                if (!string.IsNullOrEmpty(UserId)) AppendPair(sb, "User ID", UserId);
                if (!string.IsNullOrEmpty(Password)) AppendPair(sb, "Password", Password);
            }

            AppendPair(sb, "Encrypt", Encrypt == SqlEncryptMode.Mandatory ? "True" : "False");
            AppendPair(sb, "TrustServerCertificate", TrustServerCertificate ? "True" : "False");
            if (!string.IsNullOrEmpty(CertificateThumbprint))
                AppendPair(sb, "CertificateThumbprint", CertificateThumbprint);
            if (ConnectTimeoutSeconds != DefaultConnectTimeoutSeconds)
                AppendPair(sb, "Connect Timeout", ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
            if (CommandTimeoutSeconds != DefaultCommandTimeoutSeconds)
                AppendPair(sb, "Command Timeout", CommandTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
            if (!Pooling)
                AppendPair(sb, "Pooling", "False");
            if (MaxPoolSize != DefaultMaxPoolSize)
                AppendPair(sb, "Max Pool Size", MaxPoolSize.ToString(CultureInfo.InvariantCulture));
            if (PacketSize != DefaultPacketSize)
                AppendPair(sb, "Packet Size", PacketSize.ToString(CultureInfo.InvariantCulture));

            return sb.ToString();
        }

        /// <summary>
        /// Tạo khóa định danh duy nhất cho connection pool (không bao gồm mật khẩu ở dạng rõ để giảm rủi ro lộ trong bộ nhớ log,
        /// nhưng vẫn phân biệt tài khoản khác nhau bằng hàm băm SHA-256).
        /// </summary>
        internal string BuildPoolKey()
        {
            // Thêm mới: Băm mật khẩu bằng SHA-256 để khóa pool không lưu mật khẩu dạng văn bản thuần.
            byte[] pwdHash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Password));
            string pwdDigest = Convert.ToHexString(pwdHash);
            return $"{Host.ToLowerInvariant()}|{Port}|{InstanceName?.ToLowerInvariant()}|{Database.ToLowerInvariant()}|{UserId.ToLowerInvariant()}|{pwdDigest}|{(int)Encrypt}|{TrustServerCertificate}|{CertificateThumbprint}|{PacketSize}|{ApplicationName}";
        }

        /// <summary>
        /// Trả về chuỗi mô tả an toàn cho log (đã ẩn mật khẩu thành <c>***</c>).
        /// </summary>
        public string ToSafeString()
        {
            return $"Server={Host}:{Port};Database={Database};User ID={UserId};Password=***;Encrypt={Encrypt};TrustServerCertificate={TrustServerCertificate}";
        }

        /// <inheritdoc />
        public override string ToString() => ToSafeString();

        /// <summary>
        /// Thoát giá trị chuỗi kết nối an toàn khi chứa dấu <c>;</c>, <c>"</c>, <c>'</c> hoặc khoảng trắng đầu/cuối.
        /// </summary>
        public static string EscapeConnectionValue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            bool needsQuote = value.Contains(';') || value.Contains('"') || value.Contains('\'') ||
                              char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]);
            if (!needsQuote)
                return value;

            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        private static void AppendPair(StringBuilder sb, string key, string value)
        {
            if (sb.Length > 0) sb.Append(';');
            sb.Append(key).Append('=').Append(EscapeConnectionValue(value));
        }

        private static void ParseDataSource(string raw, SqlServerOptions options)
        {
            if (string.IsNullOrWhiteSpace(raw))
                throw new ArgumentException("Giá trị Server/Data Source không được để trống.");

            string s = raw.Trim();
            if (s.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(4).Trim();

            // Tách cổng dạng host,port (ưu tiên dấu phẩy theo chuẩn SQL Server)
            int commaIdx = s.LastIndexOf(',');
            if (commaIdx > 0)
            {
                string portStr = s.Substring(commaIdx + 1).Trim();
                s = s.Substring(0, commaIdx).Trim();
                if (!int.TryParse(portStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedPort) || parsedPort is < 1 or > 65535)
                    throw new ArgumentException($"Cổng TCP không hợp lệ trong Server: '{portStr}'.");
                options.Port = parsedPort;
                options.HasExplicitPort = true;
            }
            else if (s.Count(c => c == ':') == 1 && !s.StartsWith('['))
            {
                // Hỗ trợ thêm dạng host:port cho tiện sử dụng (không áp dụng cho IPv6 nhiều dấu ':')
                int colonIdx = s.LastIndexOf(':');
                string portStr = s.Substring(colonIdx + 1).Trim();
                if (int.TryParse(portStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedPort) && parsedPort is >= 1 and <= 65535)
                {
                    s = s.Substring(0, colonIdx).Trim();
                    options.Port = parsedPort;
                    options.HasExplicitPort = true;
                }
            }

            // Tách instance name dạng hostINSTANCE
            int slashIdx = s.IndexOf('\\');
            if (slashIdx >= 0)
            {
                options.InstanceName = s.Substring(slashIdx + 1).Trim();
                s = s.Substring(0, slashIdx).Trim();
            }

            if (s is "." or "(local)" or "(localdb)")
                s = "localhost";

            options.Host = s;
        }

        private static IEnumerable<(string Key, string Value)> SplitConnectionStringPairs(string connectionString)
        {
            var pairs = new List<(string Key, string Value)>();
            int i = 0;
            int len = connectionString.Length;

            while (i < len)
            {
                while (i < len && (char.IsWhiteSpace(connectionString[i]) || connectionString[i] == ';'))
                    i++;
                if (i >= len) break;

                int eqIdx = connectionString.IndexOf('=', i);
                if (eqIdx < 0)
                    throw new ArgumentException($"Cú pháp chuỗi kết nối không hợp lệ gần vị trí {i} (thiếu dấu '=').");

                string key = connectionString.Substring(i, eqIdx - i);
                i = eqIdx + 1;

                while (i < len && char.IsWhiteSpace(connectionString[i]))
                    i++;

                var valSb = new StringBuilder();
                if (i < len && (connectionString[i] == '"' || connectionString[i] == '\''))
                {
                    char quote = connectionString[i++];
                    while (i < len)
                    {
                        if (connectionString[i] == quote)
                        {
                            if (i + 1 < len && connectionString[i + 1] == quote)
                            {
                                valSb.Append(quote);
                                i += 2;
                            }
                            else
                            {
                                i++;
                                break;
                            }
                        }
                        else
                        {
                            valSb.Append(connectionString[i++]);
                        }
                    }

                    while (i < len && connectionString[i] != ';')
                        i++;
                }
                else
                {
                    int start = i;
                    while (i < len && connectionString[i] != ';')
                        i++;
                    valSb.Append(connectionString, start, i - start);
                }

                pairs.Add((key, valSb.ToString()));
                if (i < len && connectionString[i] == ';')
                    i++;
            }

            return pairs;
        }

        private static bool ParseBool(string value, bool isSspiAllowed = false)
        {
            if (isSspiAllowed && value.Equals("sspi", StringComparison.OrdinalIgnoreCase))
                return true;
            if (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("yes", StringComparison.OrdinalIgnoreCase) || value == "1")
                return true;
            if (value.Equals("false", StringComparison.OrdinalIgnoreCase) || value.Equals("no", StringComparison.OrdinalIgnoreCase) || value == "0")
                return false;
            throw new ArgumentException($"Giá trị boolean không hợp lệ: '{value}'.");
        }

        private static SqlEncryptMode ParseEncryptMode(string value)
        {
            if (value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("mandatory", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("strict", StringComparison.OrdinalIgnoreCase) ||
                value == "1")
            {
                return SqlEncryptMode.Mandatory;
            }

            if (value.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("no", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("optional", StringComparison.OrdinalIgnoreCase) ||
                value == "0")
            {
                return SqlEncryptMode.Optional;
            }

            throw new ArgumentException($"Giá trị Encrypt không hợp lệ: '{value}'.");
        }

        private static int ParsePositiveInt(string value, string key)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) || result <= 0)
                throw new ArgumentException($"Giá trị cho '{key}' phải là số nguyên dương (nhận được '{value}').");
            return result;
        }

        private static int ParseNonNegativeInt(string value, string key)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) || result < 0)
                throw new ArgumentException($"Giá trị cho '{key}' phải là số nguyên không âm (nhận được '{value}').");
            return result;
        }

        private static string NormalizeThumbprint(string value)
        {
            string cleaned = value.Replace(":", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
            if (cleaned.Length is not (40 or 64))
                throw new ArgumentException("CertificateThumbprint phải là chuỗi hex SHA-1 (40 ký tự) hoặc SHA-256 (64 ký tự).");
            return cleaned;
        }
    }
}
