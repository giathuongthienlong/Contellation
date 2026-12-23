// Thay đổi: Hỗ trợ LOGIN7 với Windows Authentication SSPI (fIntSecurity + ibSSPI/cbSSPI/cbSSPILong),
// cải thiện thông báo lỗi chứng chỉ TLS kèm dấu vân tay SHA-256, hỗ trợ AllowLegacyTls cho SQL Server cũ và miễn kiểm tra cert tự ký khi chỉ mã hóa LOGIN7.
using System.Buffers.Binary;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Các hằng số và hàm đóng gói/giải mã khung điều khiển của giao thức MS-TDS 7.4.
    /// </summary>
    internal static class TdsProtocol
    {
        public const int HeaderLength = 8;
        public const uint TdsVersion74 = 0x74000004;
        // Thêm mới: Các phiên bản TDS cũ hơn để chọn đúng phiên bản LOGIN7 theo phiên bản SQL Server đọc từ PRELOGIN.
        public const uint TdsVersion73B = 0x730B0003;
        public const uint TdsVersion73A = 0x730A0003;
        public const uint TdsVersion72 = 0x72090002;
        public const uint TdsVersion71 = 0x71000001;

        // Loại gói tin TDS (Packet Type)
        public const byte PacketSqlBatch = 0x01;
        public const byte PacketRpcRequest = 0x03;
        public const byte PacketTabularResult = 0x04;
        public const byte PacketAttention = 0x06;
        public const byte PacketBulkLoad = 0x07;
        public const byte PacketLogin7 = 0x10;
        public const byte PacketSspi = 0x11;
        public const byte PacketPreLogin = 0x12;

        // Cờ trạng thái gói tin TDS (Packet Status)
        public const byte StatusNormal = 0x00;
        public const byte StatusEom = 0x01;
        public const byte StatusIgnore = 0x02;
        public const byte StatusResetConnection = 0x08;
        public const byte StatusResetConnectionSkipTran = 0x10;

        // Token trong gói PRELOGIN
        public const byte PreLoginVersion = 0x00;
        public const byte PreLoginEncryption = 0x01;
        public const byte PreLoginInstOpt = 0x02;
        public const byte PreLoginThreadId = 0x03;
        public const byte PreLoginMars = 0x04;
        public const byte PreLoginTerminator = 0xFF;

        // Giá trị mã hóa trong gói PRELOGIN
        public const byte EncryptOff = 0x00;
        public const byte EncryptOn = 0x01;
        public const byte EncryptNotSup = 0x02;
        public const byte EncryptReq = 0x03;

        // Token luồng kết quả TDS (Tabular Result Tokens)
        public const byte TokenReturnStatus = 0x79;
        public const byte TokenColMetaData = 0x81;
        public const byte TokenOrder = 0xA9;
        public const byte TokenError = 0xAA;
        public const byte TokenInfo = 0xAB;
        public const byte TokenReturnValue = 0xAC;
        public const byte TokenLoginAck = 0xAD;
        public const byte TokenFeatureExtAck = 0xAE;
        public const byte TokenRow = 0xD1;
        public const byte TokenNbcRow = 0xD2;
        public const byte TokenEnvChange = 0xE3;
        public const byte TokenSspi = 0xED;
        public const byte TokenDone = 0xFD;
        public const byte TokenDoneProc = 0xFE;
        public const byte TokenDoneInProc = 0xFF;

        // Cờ trong token DONE / DONEPROC / DONEINPROC
        public const ushort DoneMore = 0x0001;
        public const ushort DoneError = 0x0002;
        public const ushort DoneCount = 0x0010;
        public const ushort DoneAttn = 0x0020;

        // Loại ENVCHANGE quan trọng
        public const byte EnvDatabase = 0x01;
        public const byte EnvPacketSize = 0x04;
        public const byte EnvBeginTransaction = 0x08;
        public const byte EnvCommitTransaction = 0x09;
        public const byte EnvRollbackTransaction = 0x0A;

        // ProcID chuẩn của sp_executesql trong RPC Request
        public const ushort ProcIdSpExecuteSql = 0x000A;

        /// <summary>Dựng payload cho gói PRELOGIN (TDS 7.4).</summary>
        public static byte[] BuildPreLoginPayload(SqlServerOptions options)
        {
            byte encryptByte = options.Encrypt == SqlEncryptMode.Mandatory ? EncryptOn : EncryptOff;
            // Thay đổi: Gửi INSTOPT rỗng (0x00) theo chuẩn Microsoft.Data.SqlClient trên TCP vì cổng TCP đã định danh chính xác instance.
            byte[] instBytes = new byte[] { 0x00 };

            const int optionHeaderLen = 5 * 5 + 1;
            int versionOffset = optionHeaderLen;
            int encryptOffset = versionOffset + 6;
            int instOffset = encryptOffset + 1;
            int threadOffset = instOffset + instBytes.Length;
            int marsOffset = threadOffset + 4;
            int totalLen = marsOffset + 1;

            byte[] buf = new byte[totalLen];
            int pos = 0;

            WritePreLoginOption(buf, ref pos, PreLoginVersion, (ushort)versionOffset, 6);
            WritePreLoginOption(buf, ref pos, PreLoginEncryption, (ushort)encryptOffset, 1);
            WritePreLoginOption(buf, ref pos, PreLoginInstOpt, (ushort)instOffset, (ushort)instBytes.Length);
            WritePreLoginOption(buf, ref pos, PreLoginThreadId, (ushort)threadOffset, 4);
            WritePreLoginOption(buf, ref pos, PreLoginMars, (ushort)marsOffset, 1);
            buf[pos++] = PreLoginTerminator;

            buf[versionOffset] = 1;
            buf[encryptOffset] = encryptByte;
            Buffer.BlockCopy(instBytes, 0, buf, instOffset, instBytes.Length);
            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(threadOffset, 4), Environment.CurrentManagedThreadId);
            buf[marsOffset] = 0x00;

            return buf;
        }

        private static void WritePreLoginOption(byte[] buf, ref int pos, byte token, ushort offset, ushort length)
        {
            buf[pos++] = token;
            BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(pos, 2), offset);
            pos += 2;
            BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(pos, 2), length);
            pos += 2;
        }

        /// <summary>
        /// Thêm mới: Đọc phiên bản sản phẩm SQL Server (VERSION, token 0x00) từ phản hồi PRELOGIN.
        /// Định dạng 6 byte: Major, Minor, Build (USHORT big-endian), SubBuild (USHORT). Trả về null nếu máy chủ không gửi VERSION.
        /// </summary>
        public static (byte Major, byte Minor, ushort Build)? ParsePreLoginVersion(ReadOnlySpan<byte> payload)
        {
            int pos = 0;
            while (pos < payload.Length)
            {
                byte token = payload[pos++];
                if (token == PreLoginTerminator)
                    break;

                if (pos + 4 > payload.Length)
                    throw new SqlServerException("Gói phản hồi PRELOGIN từ SQL Server không hợp lệ (bị cắt ngắn).");

                ushort offset = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(pos, 2));
                ushort length = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(pos + 2, 2));
                pos += 4;

                if (token == PreLoginVersion && length >= 4 && offset + 4 <= payload.Length)
                {
                    ushort build = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(offset + 2, 2));
                    return (payload[offset], payload[offset + 1], build);
                }
            }

            return null;
        }

        /// <summary>
        /// Thêm mới: Chọn phiên bản TDS cao nhất mà máy chủ hỗ trợ, dựa trên VERSION trong PRELOGIN.
        /// SQL Server 2012+ (11.0) dùng TDS 7.4, 2008 R2 (10.50) dùng 7.3B, 2008 (10.0) dùng 7.3A, 2005 (9.0) dùng 7.2, 2000 (8.0) dùng 7.1.
        /// Nếu không biết phiên bản máy chủ thì giữ mặc định TDS 7.4.
        /// </summary>
        public static uint SelectTdsVersion((byte Major, byte Minor, ushort Build)? serverVersion)
        {
            if (serverVersion is null)
                return TdsVersion74;

            (byte major, byte minor, _) = serverVersion.Value;
            if (major >= 11) return TdsVersion74;
            if (major == 10) return minor >= 50 ? TdsVersion73B : TdsVersion73A;
            if (major == 9) return TdsVersion72;
            if (major == 8) return TdsVersion71;
            return TdsVersion74;
        }

        /// <summary>Thêm mới: Tên ngắn của phiên bản TDS để ghi vào Trace chẩn đoán.</summary>
        public static string DescribeTdsVersion(uint tdsVersion) => tdsVersion switch
        {
            TdsVersion74 => "7.4",
            TdsVersion73B => "7.3B",
            TdsVersion73A => "7.3A",
            TdsVersion72 => "7.2",
            TdsVersion71 => "7.1",
            _ => $"0x{tdsVersion:X8}"
        };

        /// <summary>Đọc giá trị mã hóa (ENCRYPTION) từ phản hồi PRELOGIN của SQL Server.</summary>
        public static byte ParsePreLoginEncryption(ReadOnlySpan<byte> payload)
        {
            int pos = 0;
            while (pos < payload.Length)
            {
                byte token = payload[pos++];
                if (token == PreLoginTerminator)
                    break;

                if (pos + 4 > payload.Length)
                    throw new SqlServerException("Gói phản hồi PRELOGIN từ SQL Server không hợp lệ (bị cắt ngắn).");

                ushort offset = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(pos, 2));
                ushort length = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(pos + 2, 2));
                pos += 4;

                if (token == PreLoginEncryption && length >= 1 && offset < payload.Length)
                    return payload[offset];
            }

            return EncryptNotSup;
        }

        /// <summary>
        /// Dựng payload cho gói LOGIN7 (TDS 7.4). Hỗ trợ cả SQL Authentication (mật khẩu làm rối + xóa bộ đệm bằng ZeroMemory)
        /// và Windows Authentication SSPI (bật cờ <c>fIntSecurity = 0x80</c> kèm token khởi tạo SSPI).
        /// </summary>
        public static byte[] BuildLogin7Payload(SqlServerOptions options, byte[]? sspiToken = null, uint tdsVersion = TdsVersion74)
        {
            // Sửa lỗi: TDS 7.1 (SQL Server 2000) dùng header cố định 86 byte, không có ibChangePassword/cbSSPILong.
            // Các phiên bản từ TDS 7.2 trở lên dùng header 94 byte.
            bool legacy71 = tdsVersion <= TdsVersion71;
            int fixedHeaderSize = legacy71 ? 86 : 94;
            bool isWinAuth = options.IntegratedSecurity;

            byte[] hostBytes = Encoding.Unicode.GetBytes(Environment.MachineName);
            byte[] userBytes = isWinAuth ? Array.Empty<byte>() : Encoding.Unicode.GetBytes(options.UserId);
            byte[] rawPasswordBytes = isWinAuth ? Array.Empty<byte>() : Encoding.Unicode.GetBytes(options.Password);
            byte[] obfPasswordBytes = new byte[rawPasswordBytes.Length];
            byte[] appBytes = Encoding.Unicode.GetBytes(options.ApplicationName);
            // Thay đổi: Ghi đầy đủ dạng host\instance vào trường ServerName của LOGIN7 theo chuẩn MS-TDS 7.4.
            string serverField = string.IsNullOrEmpty(options.InstanceName) ? options.Host : $"{options.Host}\\{options.InstanceName}";
            byte[] serverBytes = Encoding.Unicode.GetBytes(serverField);
            byte[] libBytes = Encoding.Unicode.GetBytes("Contellation.Tds");
            byte[] langBytes = Array.Empty<byte>();
            byte[] dbBytes = Encoding.Unicode.GetBytes(options.Database ?? string.Empty);
            byte[] sspiBytes = isWinAuth && sspiToken is not null ? sspiToken : Array.Empty<byte>();

            try
            {
                for (int i = 0; i < rawPasswordBytes.Length; i++)
                {
                    byte b = rawPasswordBytes[i];
                    obfPasswordBytes[i] = (byte)(((b << 4) | (b >> 4)) ^ 0xA5);
                }

                int totalLen = fixedHeaderSize
                    + hostBytes.Length
                    + userBytes.Length
                    + obfPasswordBytes.Length
                    + appBytes.Length
                    + serverBytes.Length
                    + libBytes.Length
                    + langBytes.Length
                    + dbBytes.Length
                    + sspiBytes.Length;

                byte[] buf = new byte[totalLen];
                Span<byte> span = buf.AsSpan();

                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(0, 4), totalLen);
                // Sửa lỗi: Ghi phiên bản TDS đã chọn theo VERSION của máy chủ thay vì luôn ghi TDS 7.4.
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(4, 4), tdsVersion);
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(8, 4), options.PacketSize);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(12, 4), 0x07000000);
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(16, 4), Environment.ProcessId);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(20, 4), 0);
                buf[24] = 0xE0; // OptionFlags1: USE_DB_ON | INIT_DB_FATAL | SET_LANG_ON
                // Thay đổi: Bật bit 0x80 (fIntSecurity) trong OptionFlags2 khi dùng Windows Authentication (SSPI).
                buf[25] = isWinAuth ? (byte)0x83 : (byte)0x03;
                buf[26] = 0x00;
                buf[27] = 0x00;
                // Sửa lỗi: ClientTimeZone không được SQL Server dùng. Mẫu MS-TDS 4.2 và Microsoft.Data.SqlClient đều ghi 0.
                // Trước đây gửi giá trị âm theo múi giờ máy, khác với client của Microsoft.
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(28, 4), 0);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(32, 4), 0x00000409);

                int dataOffset = fixedHeaderSize;
                WriteVarField(buf, 36, ref dataOffset, hostBytes);
                WriteVarField(buf, 40, ref dataOffset, userBytes);
                WriteVarField(buf, 44, ref dataOffset, obfPasswordBytes);
                WriteVarField(buf, 48, ref dataOffset, appBytes);
                WriteVarField(buf, 52, ref dataOffset, serverBytes);
                // Sửa lỗi: Gán ibExtension (56..57) bằng dataOffset hiện tại (độ dài 0) theo đúng chuẩn MS-TDS 2.2.6.4.
                BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(56, 2), (ushort)dataOffset);
                BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(58, 2), 0);
                WriteVarField(buf, 60, ref dataOffset, libBytes);
                WriteVarField(buf, 64, ref dataOffset, langBytes);
                WriteVarField(buf, 68, ref dataOffset, dbBytes);
                RandomNumberGenerator.Fill(span.Slice(72, 6));

                // Ghi token SSPI vào trường ibSSPI (78..79), cbSSPI (80..81) và cbSSPILong (90..93)
                BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(78, 2), (ushort)dataOffset);
                if (sspiBytes.Length > 0)
                {
                    if (sspiBytes.Length < ushort.MaxValue)
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(80, 2), (ushort)sspiBytes.Length);
                        // Sửa lỗi: Không ghi cbSSPILong (byte 90..93) khi header TDS 7.1 chỉ dài 86 byte, tránh đè lên phần dữ liệu.
                        if (!legacy71)
                            BinaryPrimitives.WriteInt32LittleEndian(span.Slice(90, 4), 0);
                    }
                    else
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(80, 2), ushort.MaxValue);
                        // Sửa lỗi: cbSSPILong chỉ có trong header TDS 7.2 trở lên.
                        if (!legacy71)
                            BinaryPrimitives.WriteInt32LittleEndian(span.Slice(90, 4), sspiBytes.Length);
                    }
                    Buffer.BlockCopy(sspiBytes, 0, buf, dataOffset, sspiBytes.Length);
                    dataOffset += sspiBytes.Length;
                }
                else
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(80, 2), 0);
                    // Sửa lỗi: Không ghi cbSSPILong ngoài phạm vi header TDS 7.1.
                    if (!legacy71)
                        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(90, 4), 0);
                }

                // Sửa lỗi: Gán ibAtchDBFile (82..83) bằng dataOffset cuối (độ dài 0) theo đúng chuẩn MS-TDS.
                BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(82, 2), (ushort)dataOffset);
                BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(84, 2), 0);
                // Sửa lỗi: ibChangePassword/cbSSPILong chỉ tồn tại từ TDS 7.2 (header 94 byte); TDS 7.1 kết thúc header ở byte 86.
                if (!legacy71)
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(86, 2), (ushort)dataOffset);
                    BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(88, 2), 0);
                }

                return buf;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(rawPasswordBytes);
                CryptographicOperations.ZeroMemory(obfPasswordBytes);
            }
        }

        private static void WriteVarField(byte[] buf, int headerOffset, ref int dataOffset, byte[] utf16Bytes)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(headerOffset, 2), (ushort)dataOffset);
            BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(headerOffset + 2, 2), (ushort)(utf16Bytes.Length / 2));
            if (utf16Bytes.Length > 0)
            {
                Buffer.BlockCopy(utf16Bytes, 0, buf, dataOffset, utf16Bytes.Length);
                dataOffset += utf16Bytes.Length;
            }
        }

        /// <summary>Ghi khối ALL_HEADERS (22 byte) chứa TransactionDescriptor.</summary>
        public static void WriteAllHeaders(MemoryStream ms, ulong transactionDescriptor)
        {
            Span<byte> hdr = stackalloc byte[22];
            BinaryPrimitives.WriteInt32LittleEndian(hdr.Slice(0, 4), 22);
            BinaryPrimitives.WriteInt32LittleEndian(hdr.Slice(4, 4), 18);
            BinaryPrimitives.WriteUInt16LittleEndian(hdr.Slice(8, 2), 0x0002);
            BinaryPrimitives.WriteUInt64LittleEndian(hdr.Slice(10, 8), transactionDescriptor);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.Slice(18, 4), 1);
            ms.Write(hdr);
        }

        /// <summary>Dò cổng TCP động của một named instance SQL Server qua dịch vụ SQL Browser (UDP 1434).</summary>
        public static async Task<int> ResolveInstancePortAsync(string host, string instanceName, CancellationToken ct)
        {
            using var udp = new UdpClient();
            byte[] instanceAscii = Encoding.ASCII.GetBytes(instanceName);
            byte[] request = new byte[instanceAscii.Length + 2];
            request[0] = 0x04;
            Buffer.BlockCopy(instanceAscii, 0, request, 1, instanceAscii.Length);
            request[^1] = 0x00;

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

            try
            {
                await udp.SendAsync(request, request.Length, host, 1434).ConfigureAwait(false);
                UdpReceiveResult response = await udp.ReceiveAsync(timeoutCts.Token).ConfigureAwait(false);

                if (response.Buffer.Length <= 3 || response.Buffer[0] != 0x05)
                    throw new SqlServerException($"Không thể dò cổng TCP cho instance '{host}\\{instanceName}' qua SQL Browser (UDP 1434).");

                string text = Encoding.ASCII.GetString(response.Buffer, 3, response.Buffer.Length - 3);
                string[] tokens = text.Split(';');
                for (int i = 0; i + 1 < tokens.Length; i += 2)
                {
                    if (tokens[i].Equals("tcp", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(tokens[i + 1], out int port) && port is >= 1 and <= 65535)
                    {
                        return port;
                    }
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new SqlServerException(
                    $"Hết thời gian chờ SQL Browser (UDP 1434) khi dò cổng cho '{host}\\{instanceName}'. " +
                    "Hãy kiểm tra dịch vụ SQL Server Browser đang chạy hoặc chỉ định rõ cổng TCP (ví dụ Server=localhost,1433).");
            }

            throw new SqlServerException($"SQL Browser không trả về cổng TCP cho instance '{host}\\{instanceName}'. Hãy chỉ định rõ cổng (ví dụ Server={host},1433).");
        }

        /// <summary>
        /// Tạo hàm xác thực chứng chỉ X.509 kèm ghi nhận lý do từ chối và dấu vân tay SHA-256 của máy chủ
        /// để người dùng dễ chẩn đoán và ghim chứng chỉ.
        /// </summary>
        public static RemoteCertificateValidationCallback BuildCertificateValidator(
            SqlServerOptions options,
            bool isLoginOnlyEncryption,
            Action<string> onRejectionDetail)
        {
            return (_, certificate, _, sslPolicyErrors) =>
            {
                // Sửa lỗi: Theo đặc tả MS-TDS 7.4, khi Encrypt=Optional và server trả ENCRYPT_OFF (chỉ mã hóa gói LOGIN7),
                // SQL Server dùng chứng chỉ tự ký mặc định nên không xác thực danh tính chứng chỉ.
                if (isLoginOnlyEncryption || options.TrustServerCertificate)
                    return true;

                string? serverSha256 = null;
                string? subject = null;
                if (certificate is not null)
                {
                    using var cert2 = certificate as X509Certificate2 ?? new X509Certificate2(certificate);
                    subject = cert2.Subject;
                    serverSha256 = Convert.ToHexString(cert2.GetCertHash(HashAlgorithmName.SHA256));

                    if (!string.IsNullOrEmpty(options.CertificateThumbprint))
                    {
                        byte[] expected = Convert.FromHexString(options.CertificateThumbprint);
                        byte[] actual = expected.Length == 32
                            ? cert2.GetCertHash(HashAlgorithmName.SHA256)
                            : cert2.GetCertHash(HashAlgorithmName.SHA1);

                        if (actual.Length == expected.Length && CryptographicOperations.FixedTimeEquals(actual, expected))
                            return true;

                        onRejectionDetail(
                            $"Chứng chỉ máy chủ ({subject}) không khớp CertificateThumbprint đã cấu hình. " +
                            $"SHA-256 thực tế của máy chủ: {serverSha256}.");
                        return false;
                    }
                }

                if (sslPolicyErrors == SslPolicyErrors.None)
                    return true;

                onRejectionDetail(
                    $"Chứng chỉ TLS của SQL Server bị từ chối ({sslPolicyErrors}, Subject: {subject ?? "không rõ"}). " +
                    $"Nếu máy chủ dùng chứng chỉ tự ký (local/LAN), hãy ghim CertificateThumbprint={serverSha256 ?? "<SHA256>"} " +
                    "hoặc bật TrustServerCertificate=True.");
                return false;
            };
        }

        /// <summary>
        /// Trả về phiên bản TLS cho đường hầm PRELOGIN của TDS 7.4:
        /// mặc định chỉ TLS 1.2 (tương thích SQL Server 2012–2022); nếu bật <see cref="SqlServerOptions.AllowLegacyTls"/>
        /// sẽ cho phép thêm TLS 1.1/1.0 cho SQL Server cũ chưa nâng cấp TLS 1.2.
        /// </summary>
        public static SslProtocols GetEnabledTlsProtocols(SqlServerOptions options)
        {
            if (options.AllowLegacyTls)
            {
#pragma warning disable SYSLIB0039 // Cho phép tường minh TLS 1.0/1.1 chỉ khi người dùng bật AllowLegacyTls cho SQL Server cũ
                return SslProtocols.Tls12 | SslProtocols.Tls11 | SslProtocols.Tls;
#pragma warning restore SYSLIB0039
            }

            return SslProtocols.Tls12;
        }
    }

    /// <summary>
    /// Luồng cầu nối phục vụ bắt tay TLS của SQL Server (bọc/gỡ bản ghi TLS trong gói TDS PRELOGIN 0x12).
    /// </summary>
    internal sealed class TdsTlsHandshakeStream : Stream
    {
        private readonly Stream _inner;
        private readonly MemoryStream _readBuffer = new();
        private int _readOffset;

        public bool IsHandshaking { get; set; } = true;

        public TdsTlsHandshakeStream(Stream inner)
        {
            _inner = inner;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() => _inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => _inner.FlushAsync(cancellationToken);

        public override int Read(byte[] buffer, int offset, int count) =>
            ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (_readOffset < _readBuffer.Length)
            {
                int rem = (int)_readBuffer.Length - _readOffset;
                int copy = Math.Min(count, rem);
                Buffer.BlockCopy(_readBuffer.GetBuffer(), _readOffset, buffer, offset, copy);
                _readOffset += copy;
                return copy;
            }

            if (!IsHandshaking)
                return await _inner.ReadAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);

            _readBuffer.SetLength(0);
            _readOffset = 0;

            byte[] hdr = new byte[TdsProtocol.HeaderLength];
            while (true)
            {
                await ReadExactAsync(_inner, hdr, cancellationToken).ConfigureAwait(false);
                byte status = hdr[1];
                int packetLen = BinaryPrimitives.ReadUInt16BigEndian(hdr.AsSpan(2, 2));
                if (packetLen < TdsProtocol.HeaderLength)
                    throw new SqlServerException("Gói TLS PRELOGIN từ SQL Server có độ dài không hợp lệ.");

                int payloadLen = packetLen - TdsProtocol.HeaderLength;
                if (payloadLen > 0)
                {
                    byte[] payload = new byte[payloadLen];
                    await ReadExactAsync(_inner, payload, cancellationToken).ConfigureAwait(false);
                    _readBuffer.Write(payload, 0, payloadLen);
                }

                if ((status & TdsProtocol.StatusEom) != 0)
                    break;
            }

            int available = (int)_readBuffer.Length - _readOffset;
            int toCopy = Math.Min(count, available);
            Buffer.BlockCopy(_readBuffer.GetBuffer(), _readOffset, buffer, offset, toCopy);
            _readOffset += toCopy;
            return toCopy;
        }

        public override void Write(byte[] buffer, int offset, int count) =>
            WriteAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (!IsHandshaking)
            {
                await _inner.WriteAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
                return;
            }

            // Thay đổi: Reset packetId = 1 cho mỗi thông điệp TLS PRELOGIN theo chuẩn MS-TDS 2.2.3.1.5.
            const int maxPayload = 4088;
            byte packetId = 1;
            int sent = 0;
            while (sent < count)
            {
                int chunk = Math.Min(count - sent, maxPayload);
                bool isLast = sent + chunk >= count;
                byte[] packet = new byte[TdsProtocol.HeaderLength + chunk];
                packet[0] = TdsProtocol.PacketPreLogin;
                packet[1] = isLast ? TdsProtocol.StatusEom : TdsProtocol.StatusNormal;
                BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2, 2), (ushort)packet.Length);
                packet[6] = packetId++;
                Buffer.BlockCopy(buffer, offset + sent, packet, TdsProtocol.HeaderLength, chunk);

                await _inner.WriteAsync(packet, cancellationToken).ConfigureAwait(false);
                sent += chunk;
            }

            await _inner.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        // Thêm mới: Override trực tiếp ReadAsync(Memory<byte>) và WriteAsync(ReadOnlyMemory<byte>) cho SslStream trên .NET 6/8.
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_readOffset < _readBuffer.Length)
            {
                int rem = (int)_readBuffer.Length - _readOffset;
                int copy = Math.Min(buffer.Length, rem);
                _readBuffer.GetBuffer().AsSpan(_readOffset, copy).CopyTo(buffer.Span);
                _readOffset += copy;
                return copy;
            }

            if (!IsHandshaking)
                return await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);

            byte[] temp = new byte[buffer.Length];
            int n = await ReadAsync(temp, 0, temp.Length, cancellationToken).ConfigureAwait(false);
            temp.AsSpan(0, n).CopyTo(buffer.Span);
            return n;
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!IsHandshaking)
            {
                await _inner.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
                return;
            }

            byte[] temp = buffer.ToArray();
            await WriteAsync(temp, 0, temp.Length, cancellationToken).ConfigureAwait(false);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        private static async Task ReadExactAsync(Stream stream, byte[] buffer, CancellationToken ct)
        {
            int total = 0;
            while (total < buffer.Length)
            {
                int n = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct).ConfigureAwait(false);
                if (n == 0)
                    throw new IOException("SQL Server đã đóng kết nối đột ngột trong quá trình bắt tay TLS.");
                total += n;
            }
        }
    }
}
