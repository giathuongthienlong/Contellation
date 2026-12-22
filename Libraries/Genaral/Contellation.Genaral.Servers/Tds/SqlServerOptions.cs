// Thay đổi: Chuẩn hóa Host/Port/Instance ngay trong Validate() (sửa lỗi SocketException 'No such host is known' khi gán trực tiếp
// Host = ".\SQLEXPRESS" hoặc "(local)" hoặc "host,1433"), hỗ trợ Windows Authentication (SSPI trên Windows) và tùy chọn AllowLegacyTls cho SQL Server cũ.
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
        public const int DefaultPort = 1433;
        public const int DefaultConnectTimeoutSeconds = 15;
        public const int DefaultCommandTimeoutSeconds = 30;
        public const int DefaultPacketSize = 4096;
        public const int MinPacketSize = 512;
        public const int MaxPacketSize = 32767;
        public const int DefaultMaxPoolSize = 100;
        public const int DefaultIdleTimeoutSeconds = 300;
        public const int DefaultMaxResponseBytes = 64 * 1024 * 1024; // 64 MB

        /// <summary>
        /// Địa chỉ máy chủ SQL Server (hỗ trợ <c>localhost</c>, <c>.</c>, <c>(local)</c>, <c>.\SQLEXPRESS</c>, <c>host,1433</c>, <c>tcp:host,1433</c>, <c>[::1],1433</c>).
        /// </summary>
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
        /// Sử dụng Windows Authentication (<c>Trusted_Connection=True</c> / <c>Integrated Security=True</c>) qua SSPI Negotiate của Windows.
        /// Không cần cung cấp <see cref="UserId"/> hay <see cref="Password"/> khi bật tùy chọn này.
        /// </summary>
        public bool IntegratedSecurity { get; set; }

        /// <summary>Chế độ mã hóa TLS (mặc định <see cref="SqlEncryptMode.Mandatory"/> để đảm bảo bảo mật).</summary>
        public SqlEncryptMode Encrypt { get; set; } = SqlEncryptMode.Mandatory;

        /// <summary>
        /// Bỏ qua kiểm tra chuỗi chứng chỉ X.509 của máy chủ (mặc định <c>false</c> để tránh tấn công MITM).
        /// Chỉ nên bật trong mạng nội bộ/máy local dùng chứng chỉ tự ký, hoặc ưu tiên dùng <see cref="CertificateThumbprint"/>.
        /// </summary>
        public bool TrustServerCertificate { get; set; }

        /// <summary>
        /// Dấu vân tay SHA-256 (hoặc SHA-1) dạng hex của chứng chỉ máy chủ được ghim (certificate pinning).
        /// An toàn hơn nhiều so với <see cref="TrustServerCertificate"/> khi máy chủ dùng chứng chỉ tự ký.
        /// </summary>
        public string? CertificateThumbprint { get; set; }

        /// <summary>
        /// Thêm mới: Cho phép hạ xuống TLS 1.0/1.1 khi kết nối tới SQL Server cũ (2008/2012/2014 chưa cập nhật TLS 1.2)
        /// gặp lỗi Win32 <c>The client and server cannot communicate, because they do not possess a common algorithm</c>.
        /// Mặc định <c>false</c> (chỉ dùng TLS 1.2 an toàn).
        /// </summary>
        public bool AllowLegacyTls { get; set; }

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
        /// Chuẩn hóa <see cref="Host"/>, <see cref="Port"/>, <see cref="InstanceName"/> ngay cả khi người dùng gán trực tiếp
        /// (ví dụ <c>new SqlServerOptions { Host = @".\SQLEXPRESS" }</c>) và kiểm tra tính hợp lệ trước khi mở kết nối.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Host))
                throw new ArgumentException("Địa chỉ máy chủ SQL Server (Host/Server) không được để trống.", nameof(Host));

            // Sửa lỗi: Chuẩn hóa Host/Port/Instance ngay cả khi người dùng không đi qua SqlServerOptions.Parse(),
            // tránh truyền nguyên chuỗi ".\SQLEXPRESS", "(local)" hay "192.168.1.10,1433" vào TcpClient gây lỗi 'No such host is known'.
            NormalizeHostIfNeeded();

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

            if (!string.IsNullOrEmpty(CertificateThumbprint))
                CertificateThumbprint = NormalizeThumbprint(CertificateThumbprint);

            if (IntegratedSecurity)
            {
                // Thay đổi: Hỗ trợ Windows Authentication (SSPI) trên Windows; chỉ báo lỗi nền tảng nếu chạy trên Linux/macOS.
                if (!OperatingSystem.IsWindows())
                {
                    throw new PlatformNotSupportedException(
                        "Windows Authentication (Trusted_Connection / Integrated Security) chỉ chạy trên Windows. " +
                        "Trên Linux/macOS hãy dùng SQL Authentication (User ID + Password).");
                }
            }
            else if (string.IsNullOrWhiteSpace(UserId))
            {
                throw new ArgumentException("Thiếu tên đăng nhập SQL Server (User ID). Nếu muốn dùng tài khoản Windows, hãy bật IntegratedSecurity = true.");
            }
        }

        /// <summary>
        /// Phân tích chuỗi kết nối SQL Server chuẩn thành <see cref="SqlServerOptions"/>.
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

                    case "allowlegacytls":
                    case "allow legacy tls":
                        options.AllowLegacyTls = ParseBool(value);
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
            if (AllowLegacyTls)
                AppendPair(sb, "AllowLegacyTls", "True");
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
        /// Tạo khóa định danh duy nhất cho connection pool (băm mật khẩu bằng SHA-256 và phân biệt rõ IntegratedSecurity).
        /// </summary>
        internal string BuildPoolKey()
        {
            NormalizeHostIfNeeded();
            string authPart = IntegratedSecurity
                ? "WINAUTH"
                : $"SQL|{UserId.ToLowerInvariant()}|{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Password)))}";

            return $"{Host.ToLowerInvariant()}|{Port}|{InstanceName?.ToLowerInvariant()}|{Database.ToLowerInvariant()}|{authPart}|{(int)Encrypt}|{TrustServerCertificate}|{AllowLegacyTls}|{CertificateThumbprint}|{PacketSize}|{ApplicationName}";
        }

        /// <summary>Trả về chuỗi mô tả an toàn cho log (đã ẩn mật khẩu thành <c>***</c>).</summary>
        public string ToSafeString()
        {
            string auth = IntegratedSecurity ? "Trusted_Connection=True" : $"User ID={UserId};Password=***";
            string inst = string.IsNullOrEmpty(InstanceName) ? string.Empty : $"\\{InstanceName}";
            return $"Server={Host}{inst}:{Port};Database={Database};{auth};Encrypt={Encrypt};TrustServerCertificate={TrustServerCertificate}";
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

        private void NormalizeHostIfNeeded()
        {
            if (string.IsNullOrWhiteSpace(Host))
                return;

            string trimmed = Host.Trim();
            bool needsParse = trimmed.Contains('\\') ||
                              trimmed.Contains(',') ||
                              trimmed.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) ||
                              trimmed.StartsWith("np:", StringComparison.OrdinalIgnoreCase) ||
                              trimmed.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase) ||
                              trimmed.StartsWith("(local", StringComparison.OrdinalIgnoreCase) ||
                              trimmed == "." ||
                              trimmed.StartsWith('[') ||
                              trimmed.Count(c => c == ':') == 1;

            if (needsParse)
                ParseDataSource(trimmed, this);
            else
                Host = trimmed;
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

            // Chặn giao thức không phải TCP với thông báo rõ ràng
            if (s.StartsWith("np:", StringComparison.OrdinalIgnoreCase) || s.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase))
                throw new NotSupportedException("Trình điều khiển TDS thuần .NET kết nối qua TCP/IP. Hãy bật giao thức TCP/IP trong SQL Server Configuration Manager và dùng dạng host,port hoặc host\\INSTANCE.");

            if (s.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
                throw new NotSupportedException("SQL Server LocalDB ((localdb)\\...) chỉ chạy qua Named Pipes cục bộ, không mở cổng TCP. Hãy dùng SQL Server / SQL Express đã bật TCP/IP (ví dụ .\\SQLEXPRESS hoặc localhost,1433).");

            if (s.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(4).Trim();

            // Tách cổng dạng host,port (chuẩn SQL Server)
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
            if (s.StartsWith('['))
            {
                // Hỗ trợ IPv6 dạng [::1] hoặc [::1]:1433
                int closeBracket = s.IndexOf(']');
                if (closeBracket > 1)
                {
                    string ipv6 = s.Substring(1, closeBracket - 1).Trim();
                    string rest = s.Substring(closeBracket + 1).Trim();
                    if (rest.StartsWith(':') && int.TryParse(rest.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedPort) && parsedPort is >= 1 and <= 65535)
                    {
                        options.Port = parsedPort;
                        options.HasExplicitPort = true;
                    }
                    s = ipv6;
                }
            }
            else if (s.Count(c => c == ':') == 1)
            {
                // Hỗ trợ thêm dạng host:port cho tiện sử dụng
                int colonIdx = s.LastIndexOf(':');
                string portStr = s.Substring(colonIdx + 1).Trim();
                if (int.TryParse(portStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedPort) && parsedPort is >= 1 and <= 65535)
                {
                    s = s.Substring(0, colonIdx).Trim();
                    options.Port = parsedPort;
                    options.HasExplicitPort = true;
                }
            }

            // Tách instance name dạng host\INSTANCE (xử lý cả trường hợp có dấu \ thừa)
            int slashIdx = s.IndexOf('\\');
            if (slashIdx >= 0)
            {
                string inst = s.Substring(slashIdx + 1).Trim().TrimStart('\\');
                s = s.Substring(0, slashIdx).Trim();
                if (!string.IsNullOrEmpty(inst) && !inst.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase))
                    options.InstanceName = inst;
                else
                    options.InstanceName = null;
            }

            // Sửa lỗi: Chuẩn hóa các bí danh máy cục bộ ('.', '(local)', 'localhost') sang '127.0.0.1' khi cần kết nối TCP/UDP
            // để tránh lỗi DNS 'No such host is known' trên một số cấu hình Windows.
            if (s is "." or "" || s.Equals("(local)", StringComparison.OrdinalIgnoreCase))
                s = "127.0.0.1";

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
