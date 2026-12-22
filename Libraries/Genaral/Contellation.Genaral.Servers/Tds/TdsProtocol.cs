// Thêm mới: Định nghĩa giao thức MS-TDS 7.4 (PreLogin, TLS bọc trong gói PreLogin, Login7, SQL Browser UDP 1434).
// Thiết kế thuần .NET BCL, không cần thư viện ngoài hay mã unsafe.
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

        /// <summary>
        /// Dựng payload cho gói PRELOGIN (TDS 7.4).
        /// </summary>
        public static byte[] BuildPreLoginPayload(SqlServerOptions options)
        {
            byte encryptByte = options.Encrypt == SqlEncryptMode.Mandatory ? EncryptOn : EncryptOff;
            byte[] instBytes = string.IsNullOrEmpty(options.InstanceName)
                ? new byte[] { 0x00 }
                : Encoding.ASCII.GetBytes(options.InstanceName + "\0");

            // 5 tùy chọn * 5 byte + 1 byte terminator (0xFF) = 26 byte tiêu đề tùy chọn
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

            // VERSION: 1.0.0.0, SubBuild 0
            buf[versionOffset] = 1;
            buf[encryptOffset] = encryptByte;
            Buffer.BlockCopy(instBytes, 0, buf, instOffset, instBytes.Length);
            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(threadOffset, 4), Environment.CurrentManagedThreadId);
            buf[marsOffset] = 0x00; // Tắt MARS để giữ luồng gói tuần tự và ổn định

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
        /// Đọc giá trị mã hóa (ENCRYPTION) từ phản hồi PRELOGIN của SQL Server.
        /// </summary>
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
        /// Dựng payload cho gói LOGIN7 (TDS 7.4) với mật khẩu được làm rối theo đặc tả MS-TDS
        /// và xóa sạch bộ đệm mật khẩu tạm ngay trong khối <c>finally</c>.
        /// </summary>
        public static byte[] BuildLogin7Payload(SqlServerOptions options)
        {
            const int fixedHeaderSize = 94;

            byte[] hostBytes = Encoding.Unicode.GetBytes(Environment.MachineName);
            byte[] userBytes = Encoding.Unicode.GetBytes(options.UserId);
            byte[] rawPasswordBytes = Encoding.Unicode.GetBytes(options.Password);
            byte[] obfPasswordBytes = new byte[rawPasswordBytes.Length];
            byte[] appBytes = Encoding.Unicode.GetBytes(options.ApplicationName);
            byte[] serverBytes = Encoding.Unicode.GetBytes(options.Host);
            byte[] libBytes = Encoding.Unicode.GetBytes("Contellation.Tds");
            byte[] langBytes = Array.Empty<byte>();
            byte[] dbBytes = Encoding.Unicode.GetBytes(options.Database ?? string.Empty);

            try
            {
                // Làm rối mật khẩu theo chuẩn MS-TDS 2.2.6.4: đảo 4 bit cao/thấp của từng byte rồi XOR 0xA5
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
                    + dbBytes.Length;

                byte[] buf = new byte[totalLen];
                Span<byte> span = buf.AsSpan();

                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(0, 4), totalLen);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(4, 4), TdsVersion74);
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(8, 4), options.PacketSize);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(12, 4), 0x07000000); // ClientProgVer
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(16, 4), Environment.ProcessId);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(20, 4), 0); // ConnectionID
                buf[24] = 0xE0; // OptionFlags1: USE_DB_ON | INIT_DB_FATAL | SET_LANG_ON
                buf[25] = 0x03; // OptionFlags2: INIT_LANG_FATAL | ODBC_ON
                buf[26] = 0x00; // TypeFlags
                buf[27] = 0x00; // OptionFlags3
                int tzMinutes = -(int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;
                BinaryPrimitives.WriteInt32LittleEndian(span.Slice(28, 4), tzMinutes);
                BinaryPrimitives.WriteUInt32LittleEndian(span.Slice(32, 4), 0x00000409); // en-US LCID

                int dataOffset = fixedHeaderSize;
                WriteVarField(buf, 36, ref dataOffset, hostBytes);
                WriteVarField(buf, 40, ref dataOffset, userBytes);
                WriteVarField(buf, 44, ref dataOffset, obfPasswordBytes);
                WriteVarField(buf, 48, ref dataOffset, appBytes);
                WriteVarField(buf, 52, ref dataOffset, serverBytes);
                // 56..59: Extension (0, 0)
                WriteVarField(buf, 60, ref dataOffset, libBytes);
                WriteVarField(buf, 64, ref dataOffset, langBytes);
                WriteVarField(buf, 68, ref dataOffset, dbBytes);
                // 72..77: ClientID (6 byte ngẫu nhiên an toàn)
                RandomNumberGenerator.Fill(span.Slice(72, 6));
                // 78..93: SSPI, AtchDBFile, ChangePassword, SSPILong đều bằng 0

                return buf;
            }
            finally
            {
                // Bảo mật: xóa sạch vùng nhớ chứa mật khẩu gốc và mật khẩu đã làm rối ngay khi đóng gói xong.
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

        /// <summary>
        /// Ghi khối ALL_HEADERS (22 byte) chứa TransactionDescriptor bắt buộc ở đầu mỗi gói SQL Batch / RPC (TDS 7.2+).
        /// </summary>
        public static void WriteAllHeaders(MemoryStream ms, ulong transactionDescriptor)
        {
            Span<byte> hdr = stackalloc byte[22];
            BinaryPrimitives.WriteInt32LittleEndian(hdr.Slice(0, 4), 22);       // TotalLength
            BinaryPrimitives.WriteInt32LittleEndian(hdr.Slice(4, 4), 18);       // HeaderLength
            BinaryPrimitives.WriteUInt16LittleEndian(hdr.Slice(8, 2), 0x0002);  // TransactionDescriptor header type
            BinaryPrimitives.WriteUInt64LittleEndian(hdr.Slice(10, 8), transactionDescriptor);
            BinaryPrimitives.WriteUInt32LittleEndian(hdr.Slice(18, 4), 1);      // OutstandingRequestCount
            ms.Write(hdr);
        }

        /// <summary>
        /// Dò cổng TCP động của một named instance SQL Server qua dịch vụ SQL Browser (UDP 1434).
        /// </summary>
        public static async Task<int> ResolveInstancePortAsync(string host, string instanceName, CancellationToken ct)
        {
            using var udp = new UdpClient();
            byte[] instanceAscii = Encoding.ASCII.GetBytes(instanceName);
            byte[] request = new byte[instanceAscii.Length + 2];
            request[0] = 0x04; // CLNT_UCAST_INST
            Buffer.BlockCopy(instanceAscii, 0, request, 1, instanceAscii.Length);
            request[^1] = 0x00;

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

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

            throw new SqlServerException($"SQL Browser không trả về cổng TCP cho instance '{host}\\{instanceName}'. Hãy chỉ định rõ cổng (ví dụ Server={host},1433).");
        }

        /// <summary>
        /// Tạo hàm xác thực chứng chỉ X.509 cho <see cref="SslStream"/>:
        /// mặc định từ chối mọi chứng chỉ không hợp lệ; hỗ trợ ghim dấu vân tay (so sánh thời gian hằng)
        /// hoặc bỏ qua nếu người dùng bật tường minh <c>TrustServerCertificate=True</c>.
        /// </summary>
        public static RemoteCertificateValidationCallback BuildCertificateValidator(SqlServerOptions options)
        {
            return (_, certificate, _, sslPolicyErrors) =>
            {
                if (options.TrustServerCertificate)
                    return true;

                // Ưu tiên kiểm tra ghim chứng chỉ (certificate pinning) với so sánh thời gian hằng chống timing attack.
                if (!string.IsNullOrEmpty(options.CertificateThumbprint) && certificate is not null)
                {
                    using var cert2 = certificate as X509Certificate2 ?? new X509Certificate2(certificate);
                    byte[] expected = Convert.FromHexString(options.CertificateThumbprint);
                    byte[] actual = expected.Length == 32
                        ? cert2.GetCertHash(HashAlgorithmName.SHA256)
                        : cert2.GetCertHash(HashAlgorithmName.SHA1);

                    return actual.Length == expected.Length && CryptographicOperations.FixedTimeEquals(actual, expected);
                }

                return sslPolicyErrors == SslPolicyErrors.None;
            };
        }

        /// <summary>
        /// Giao thức TLS 1.2 dùng cho đường hầm TLS bọc trong PRELOGIN của MS-TDS 7.4
        /// (chặn TLS 1.0/1.1/SSL3; lưu ý SQL Server chỉ dùng TLS 1.3 với TDS 8.0).
        /// </summary>
        public static SslProtocols AllowedTlsProtocols => SslProtocols.Tls12;
    }

    /// <summary>
    /// Luồng cầu nối phục vụ bắt tay TLS của SQL Server:
    /// trong giai đoạn bắt tay (<see cref="IsHandshaking"/> = true), mọi bản ghi TLS được bọc/gỡ trong gói TDS PRELOGIN (0x12);
    /// sau khi bắt tay xong sẽ chuyển sang chế độ truyền thẳng trực tiếp xuống <see cref="NetworkStream"/>.
    /// </summary>
    internal sealed class TdsTlsHandshakeStream : Stream
    {
        private readonly Stream _inner;
        private readonly MemoryStream _readBuffer = new();
        private int _readOffset;
        private byte _packetId = 1;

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
            // Sửa lỗi: Luôn đọc nốt byte còn lại trong _readBuffer trước khi chuyển sang đọc thẳng _inner sau khi bắt tay TLS kết thúc.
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

            if (_readOffset >= _readBuffer.Length)
            {
                _readBuffer.SetLength(0);
                _readOffset = 0;

                // Đọc đủ một thông điệp TDS PRELOGIN (có thể gồm nhiều gói cho tới cờ EOM)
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

            // Bọc bản ghi TLS gửi đi thành một hoặc nhiều gói TDS PRELOGIN (0x12)
            const int maxPayload = 4088;
            int sent = 0;
            while (sent < count)
            {
                int chunk = Math.Min(count - sent, maxPayload);
                bool isLast = sent + chunk >= count;
                byte[] packet = new byte[TdsProtocol.HeaderLength + chunk];
                packet[0] = TdsProtocol.PacketPreLogin;
                packet[1] = isLast ? TdsProtocol.StatusEom : TdsProtocol.StatusNormal;
                BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2, 2), (ushort)packet.Length);
                packet[6] = _packetId++;
                Buffer.BlockCopy(buffer, offset + sent, packet, TdsProtocol.HeaderLength, chunk);

                await _inner.WriteAsync(packet, cancellationToken).ConfigureAwait(false);
                sent += chunk;
            }

            await _inner.FlushAsync(cancellationToken).ConfigureAwait(false);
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
