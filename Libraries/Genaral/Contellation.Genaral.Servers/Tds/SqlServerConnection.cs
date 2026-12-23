// Thêm mới: Lớp kết nối SQL Server thuần .NET (MS-TDS 7.4 over TCP + TLS 1.2/1.3),
// hỗ trợ truy vấn batch, truy vấn tham số hóa RPC sp_executesql, giao dịch và hủy lệnh an toàn.
using System.Data;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Kết nối trực tiếp tới SQL Server bằng giao thức MS-TDS 7.4 thuần C# (không phụ thuộc thư viện ngoài).
    /// </summary>
    public sealed class SqlServerConnection : IAsyncDisposable, IDisposable
    {
        private readonly SqlServerOptions _options;
        private readonly SemaphoreSlim _ioLock = new(1, 1);

        private TcpClient? _tcp;
        private NetworkStream? _networkStream;
        private SslStream? _sslStream;
        private TdsPacketIO? _packetIo;

        private ulong _transactionDescriptor;
        private bool _needsResetOnNextCommand;
        private bool _isOpen;
        private bool _isBroken;
        private bool _disposed;
        private DateTime _lastUsedUtc = DateTime.UtcNow;
        // Thêm mới: Nhật ký các bước bắt tay/thực thi giúp chẩn đoán ngay chính xác bước nào gặp sự cố mạng trên máy thật.
        private readonly List<string> _trace = new();

        internal string TraceSummary => string.Join(" -> ", _trace);

        /// <summary>Cổng TCP thực tế đã kết nối (kể cả sau khi dò SQL Browser).</summary>
        internal int ResolvedPort { get; private set; }

        /// <summary>Mã ENCRYPTION mà SQL Server trả về ở gói PRELOGIN.</summary>
        internal byte? LastServerEncrypt { get; private set; }

        /// <summary>Phiên bản TLS đã thương lượng (nếu có).</summary>
        internal string? NegotiatedTlsProtocol { get; private set; }

        /// <summary>Cấu hình kết nối hiện tại (đã phân tích).</summary>
        public SqlServerOptions Options => _options;

        /// <summary>Cho biết kết nối đang mở và socket chưa bị máy chủ đóng (kiểm tra thêm bằng Socket.Poll).</summary>
        public bool IsOpen => _isOpen && !_isBroken && !_disposed && IsSocketAlive();

        /// <summary>
        /// Thêm mới: Các bản SQL Server 2008/2008 R2 chưa có bản vá KB2653857 có thể đóng kết nối ngay sau LOGIN7 khi TLS 1.0 tách bản ghi.
        /// 2008 R2 RTM/SP1 trước CU6, và 2008 trước SP3 CU3.
        /// </summary>
        private static bool IsLegacyTlsSplitBugVersion((byte Major, byte Minor, ushort Build) version)
        {
            // 10.50.1600 là RTM. Bản vá có từ SP1 CU6 và chắc chắn có trong SP2 (10.50.4000).
            if (version.Major == 10 && version.Minor == 50)
                return version.Build < 4000;
            if (version.Major == 10 && version.Minor == 0)
                return true;
            return false;
        }

        private bool IsSocketAlive()
        {
            if (_tcp is null || !_tcp.Connected) return false;
            try
            {
                Socket s = _tcp.Client;
                return !(s.Poll(0, SelectMode.SelectRead) && s.Available == 0);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Mô tả trạng thái socket để đưa vào thông báo lỗi chẩn đoán.</summary>
        private string DescribeSocket()
        {
            try
            {
                if (_tcp is null) return "Tcp=null";
                Socket s = _tcp.Client;
                return $"TcpConnected={_tcp.Connected}, PollRead={s.Poll(0, SelectMode.SelectRead)}, Available={s.Available}, isOpenFlag={_isOpen}, broken={_isBroken}";
            }
            catch (Exception ex)
            {
                return $"SocketStateError={ex.GetType().Name}";
            }
        }

        /// <summary>Cho biết kết nối đang ở trong một giao dịch chưa Commit/Rollback.</summary>
        public bool HasActiveTransaction => _transactionDescriptor != 0;

        /// <summary>Thời điểm sử dụng gần nhất (UTC), dùng cho cơ chế thu hồi kết nối rảnh của pool.</summary>
        internal DateTime LastUsedUtc => _lastUsedUtc;

        /// <summary>Hook nội bộ phục vụ kiểm thử luồng SSPI trên hệ điều hành không phải Windows.</summary>
        internal Func<byte[]?, byte[]>? SspiHandlerOverride { get; set; }

        /// <summary>Đánh dấu yêu cầu gửi cờ RESETCONNECTION ở lệnh tiếp theo khi lấy lại kết nối từ pool.</summary>
        internal void MarkForReset() => _needsResetOnNextCommand = true;

        /// <summary>Tạo kết nối mới từ chuỗi kết nối SQL Server.</summary>
        public SqlServerConnection(string connectionString)
            : this(SqlServerOptions.Parse(connectionString))
        {
        }

        /// <summary>Tạo kết nối mới từ đối tượng cấu hình <see cref="SqlServerOptions"/>.</summary>
        public SqlServerConnection(SqlServerOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Mở kết nối TCP, thương lượng PRELOGIN, thiết lập TLS 1.2/1.3 (khi cần) và đăng nhập LOGIN7 (TDS 7.4).
        /// </summary>
        public async Task OpenAsync(CancellationToken ct = default)
        {
            ThrowIfDisposed();
            if (_isOpen)
                return;

            _options.Validate();

            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connectCts.CancelAfter(TimeSpan.FromSeconds(_options.ConnectTimeoutSeconds));
            CancellationToken token = connectCts.Token;

            // Thêm mới: Ghi nhận chính xác giai đoạn bắt tay để nếu gặp lỗi mạng/TLS/SSPI sẽ báo rõ bước nào bị ngắt.
            string stage = "ResolveInstancePort";
            int port = _options.Port;
            byte? serverEncryptByte = null;
            // Thêm mới: Giữ VERSION máy chủ để khi LOGIN7 bị đóng kết nối có thể nhận ra SQL Server 2008/2008 R2 cũ (KB2653857).
            (byte Major, byte Minor, ushort Build)? serverVersion = null;

            try
            {
                _trace.Clear();
                if (!string.IsNullOrEmpty(_options.InstanceName) && !_options.HasExplicitPort)
                {
                    port = await TdsProtocol.ResolveInstancePortAsync(_options.Host, _options.InstanceName, token).ConfigureAwait(false);
                    _trace.Add($"BrowserPort({port})");
                }

                ResolvedPort = port;
                stage = "TcpConnect";
                _tcp = new TcpClient { NoDelay = true };
                await _tcp.ConnectAsync(_options.Host, port, token).ConfigureAwait(false);
                _trace.Add($"Tcp({_options.Host}:{port})");
                _networkStream = _tcp.GetStream();
                _packetIo = new TdsPacketIO(_networkStream, _options.PacketSize, _options.MaxResponseBytes);

                // Bước 1: PRELOGIN
                stage = "PreLogin";
                byte[] preLoginReq = TdsProtocol.BuildPreLoginPayload(_options);
                await _packetIo.WriteMessageAsync(TdsProtocol.PacketPreLogin, preLoginReq, resetConnection: false, token).ConfigureAwait(false);
                byte[] preLoginResp = await _packetIo.ReadMessageAsync(token).ConfigureAwait(false);
                byte serverEncrypt = TdsProtocol.ParsePreLoginEncryption(preLoginResp);
                serverEncryptByte = serverEncrypt;
                LastServerEncrypt = serverEncrypt;
                // Thêm mới: Đọc VERSION máy chủ từ PRELOGIN để ghi Trace và chọn phiên bản TDS phù hợp trước khi dựng LOGIN7.
                serverVersion = TdsProtocol.ParsePreLoginVersion(preLoginResp);
                uint loginTdsVersion = TdsProtocol.SelectTdsVersion(serverVersion);
                string versionText = serverVersion is null
                    ? "không rõ"
                    : $"{serverVersion.Value.Major}.{serverVersion.Value.Minor}.{serverVersion.Value.Build}";
                _trace.Add($"PreLogin(Ver={versionText},Enc=0x{serverEncrypt:X2})");

                // Kiểm tra chính sách bảo mật: không bao giờ âm thầm hạ cấp mã hóa khi người dùng bật Encrypt=Mandatory
                bool useTlsForLogin = false;
                bool keepTlsAfterLogin = false;

                if (serverEncrypt == TdsProtocol.EncryptNotSup)
                {
                    if (_options.Encrypt == SqlEncryptMode.Mandatory)
                        throw new SqlServerException("SQL Server không hỗ trợ mã hóa TLS, nhưng cấu hình kết nối yêu cầu Encrypt=Mandatory.");
                }
                else if (serverEncrypt == TdsProtocol.EncryptOff)
                {
                    if (_options.Encrypt == SqlEncryptMode.Mandatory)
                        throw new SqlServerException("SQL Server từ chối mã hóa toàn phiên (ENCRYPT_OFF), nhưng cấu hình kết nối yêu cầu Encrypt=Mandatory.");
                    // Theo đặc tả MS-TDS: mã hóa riêng gói LOGIN7 rồi quay lại luồng thường
                    useTlsForLogin = true;
                    keepTlsAfterLogin = false;
                }
                else if (serverEncrypt is TdsProtocol.EncryptOn or TdsProtocol.EncryptReq)
                {
                    useTlsForLogin = true;
                    keepTlsAfterLogin = true;
                }

                // Bước 2: Bắt tay TLS bọc trong khung TDS PRELOGIN (0x12)
                // Sửa lỗi: Dùng X509RevocationMode.NoCheck để tránh lỗi kiểm tra CRL trong LAN; miễn kiểm tra cert tự ký khi chỉ mã hóa LOGIN7;
                // ghi nhận chi tiết lỗi chứng chỉ (kèm SHA-256) và lỗi không chung thuật toán TLS (AllowLegacyTls).
                TdsTlsHandshakeStream? tlsBridge = null;
                if (useTlsForLogin)
                {
                    stage = "TlsHandshake";
                    string? certRejectionDetail = null;
                    bool isLoginOnlyEncryption = !keepTlsAfterLogin;

                    tlsBridge = new TdsTlsHandshakeStream(_networkStream);
                    _sslStream = new SslStream(
                        tlsBridge,
                        leaveInnerStreamOpen: true,
                        userCertificateValidationCallback: TdsProtocol.BuildCertificateValidator(
                            _options,
                            isLoginOnlyEncryption,
                            detail => certRejectionDetail = detail));

                    var sslAuthOptions = new SslClientAuthenticationOptions
                    {
                        TargetHost = _options.Host,
                        EnabledSslProtocols = TdsProtocol.GetEnabledTlsProtocols(_options),
                        CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck
                    };

                    try
                    {
                        await _sslStream.AuthenticateAsClientAsync(sslAuthOptions, token).ConfigureAwait(false);
                    }
                    catch (System.Security.Authentication.AuthenticationException ex)
                    {
                        if (!string.IsNullOrEmpty(certRejectionDetail))
                            throw new System.Security.Authentication.AuthenticationException(certRejectionDetail, ex);

                        if (ex.InnerException is System.ComponentModel.Win32Exception w32 &&
                            (w32.NativeErrorCode == unchecked((int)0x80090331) || w32.Message.Contains("common algorithm", StringComparison.OrdinalIgnoreCase)))
                        {
                            throw new System.Security.Authentication.AuthenticationException(
                                "Bắt tay TLS 1.2 thất bại vì máy chủ SQL Server không hỗ trợ chung giao thức/thuật toán TLS " +
                                "(thường gặp trên SQL Server 2008/2012/2014 cũ chỉ bật TLS 1.0/1.1). " +
                                "Nếu máy chủ cũ chưa thể nâng cấp TLS 1.2, hãy bật AllowLegacyTls=True (hoặc Encrypt=False trong mạng nội bộ).",
                                ex);
                        }

                        throw;
                    }

                    NegotiatedTlsProtocol = _sslStream.SslProtocol.ToString();
                    // Thêm mới: Ghi bộ mã hóa TLS để biết phiên TLS 1.0 có dùng CBC (dễ bị tách bản ghi 1/n-1) hay không.
                    _trace.Add($"Tls({NegotiatedTlsProtocol},{_sslStream.NegotiatedCipherSuite})");
                    tlsBridge.IsHandshaking = false;
                    _packetIo.SetStream(_sslStream);
                }

                // Bước 3: Gửi gói LOGIN7 (TDS 7.4) — hỗ trợ cả SQL Auth và Windows Authentication (SSPI Negotiate)
                stage = "Login7";
                using WindowsSspiAuth? sspi = _options.IntegratedSecurity && SspiHandlerOverride is null
                    ? new WindowsSspiAuth(_options.Host, port, _options.InstanceName)
                    : null;

                byte[]? initialSspiToken = _options.IntegratedSecurity
                    ? (SspiHandlerOverride is not null ? SspiHandlerOverride(null) : sspi!.GetOutgoingBlob(null))
                    : null;

                // Sửa lỗi: Dựng LOGIN7 theo phiên bản TDS mà máy chủ hỗ trợ (lấy từ PRELOGIN VERSION), không luôn dùng TDS 7.4.
                byte[] loginPayload = TdsProtocol.BuildLogin7Payload(_options, initialSspiToken, loginTdsVersion);
                await _packetIo.WriteMessageAsync(TdsProtocol.PacketLogin7, loginPayload, resetConnection: false, token).ConfigureAwait(false);
                string tdsText = TdsProtocol.DescribeTdsVersion(loginTdsVersion);
                _trace.Add(_options.IntegratedSecurity
                    ? $"Login7(WinAuth,tds={tdsText},sspi={initialSspiToken?.Length ?? 0}B)"
                    : $"Login7(SqlAuth,tds={tdsText})");

                // Nếu chỉ mã hóa gói LOGIN7 (Encrypt=Optional + Server ENCRYPT_OFF), chuyển về NetworkStream trước khi đọc phản hồi
                if (useTlsForLogin && !keepTlsAfterLogin)
                {
                    _packetIo.SetStream(_networkStream);
                }

                // Vòng đọc phản hồi đăng nhập: với Windows Auth có thể trao đổi thêm 1..N gói SSPI (0xED -> 0x11) trước khi nhận LOGINACK
                TdsExecutionResult loginResult;
                int maxSspiRounds = 8;
                while (true)
                {
                    byte[] loginResp = await _packetIo.ReadMessageAsync(token).ConfigureAwait(false);
                    loginResult = TdsTokenParser.Parse(loginResp);

                    if (loginResult.NegotiatedPacketSize.HasValue)
                        _packetIo.SetPacketSize(loginResult.NegotiatedPacketSize.Value);

                    // Thêm mới: Ghi chuỗi token của từng phản hồi đăng nhập (kể cả ERROR/INFO) để chẩn đoán.
                    _trace.Add("Tokens=[" + string.Join(",", loginResult.TokenTrace) + "]"
                        + (loginResult.Errors.Count > 0 ? " ERROR(" + string.Join(";", loginResult.Errors.Select(e => e.Number + ":" + e.Message)) + ")" : "")
                        + (loginResult.InfoMessages.Count > 0 ? " INFO(" + string.Join(";", loginResult.InfoMessages.Select(e => e.Number + ":" + e.Message)) + ")" : ""));

                    if (loginResult.Errors.Count > 0)
                        throw new SqlServerException(loginResult.Errors);

                    if (loginResult.LoginSucceeded)
                    {
                        // Thêm mới: Ghi phiên bản TDS máy chủ xác nhận để đối chiếu với phiên bản đã gửi trong LOGIN7.
                        _trace.Add(loginResult.LoginAckTdsVersion is uint ack
                            ? $"LoginAck(OK,tds={TdsProtocol.DescribeTdsVersion(ack)})"
                            : "LoginAck(OK)");
                        break;
                    }

                    if (_options.IntegratedSecurity && loginResult.SspiChallenge is not null)
                    {
                        if (--maxSspiRounds < 0)
                            throw new SqlServerException("Quá trình trao đổi gói SSPI (Windows Authentication) vượt quá số vòng cho phép.");

                        stage = $"SspiRound({8 - maxSspiRounds})";
                        byte[] nextToken = SspiHandlerOverride is not null
                            ? SspiHandlerOverride(loginResult.SspiChallenge)
                            : sspi!.GetOutgoingBlob(loginResult.SspiChallenge);

                        // Sửa lỗi: Khi SSPI hoàn tất mà không sinh token (out=0B), KHÔNG gửi gói SSPI 0x11 rỗng.
                        // Gói 0x11 rỗng là vi phạm giao thức: SQL Server vẫn có thể trả LOGINACK rồi đóng kết nối ngay sau đó.
                        // Chỉ đọc tiếp phản hồi kế tiếp (thường chứa LOGINACK).
                        if (nextToken.Length > 0)
                            await _packetIo.WriteMessageAsync(TdsProtocol.PacketSspi, nextToken, resetConnection: false, token).ConfigureAwait(false);

                        _trace.Add($"{stage}(in={loginResult.SspiChallenge.Length}B,out={nextToken.Length}B{(nextToken.Length == 0 ? ",skip-empty-sspi" : "")})");
                        continue;
                    }

                    throw new SqlServerException("Đăng nhập SQL Server thất bại (không nhận được token LOGINACK).");
                }

                _isOpen = true;
                _lastUsedUtc = DateTime.UtcNow;

                // Thêm mới: Sau khi nhận LOGINACK, kiểm tra máy chủ đã đóng socket hay chưa.
                // Nếu đã đóng, báo ngay kèm Trace thay vì để lệnh SELECT 1 sau đó báo mơ hồ "chưa mở hoặc đã bị ngắt".
                if (!IsSocketAlive())
                {
                    _trace.Add("SocketClosedAfterLogin");
                    throw new SqlServerException(
                        $"[Giai đoạn: AfterLogin | {_options.Host}:{port} | ServerEncrypt={(serverEncryptByte.HasValue ? $"0x{serverEncryptByte.Value:X2}" : "chưa nhận")} | TLS={NegotiatedTlsProtocol ?? "none"} | Trace: {TraceSummary} | {DescribeSocket()}] " +
                        "SQL Server đã đóng kết nối ngay sau khi đăng nhập.");
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException)
            {
                _isBroken = true;
                CloseUnderlying();
                string encInfo = serverEncryptByte.HasValue ? $"0x{serverEncryptByte.Value:X2}" : "chưa nhận";
                // Thêm mới: SQL Server 2008/2008 R2 trước bản vá KB2653857 đóng kết nối khi bản ghi TLS của LOGIN7 bị tách (BEAST 1/n-1).
                string legacyHint = "";
                if (stage == "Login7" && NegotiatedTlsProtocol == "Tls" && serverVersion is { } ver && IsLegacyTlsSplitBugVersion(ver))
                {
                    legacyHint = " SQL Server 2008/2008 R2 bản cũ không xử lý được LOGIN7 khi dữ liệu TLS 1.0 bị tách thành nhiều bản ghi (KB2653857). " +
                        "Hãy cài SQL Server 2008 R2 SP2 trở lên (hoặc SQL Server 2008 SP3 CU3) trên máy chủ.";
                }

                throw new SqlServerException(
                    $"[Giai đoạn: {stage} | {_options.Host}:{port} | ServerEncrypt={encInfo} | TLS={NegotiatedTlsProtocol ?? "none"} | Trace: {TraceSummary}] " +
                    $"Lỗi kết nối tới SQL Server: {ex.Message}{legacyHint}",
                    ex);
            }
            catch
            {
                _isBroken = true;
                CloseUnderlying();
                throw;
            }
        }

        /// <summary>
        /// Thực thi một câu lệnh SQL dạng Batch (0x01) không có tham số.
        /// </summary>
        internal async Task<TdsExecutionResult> ExecuteBatchAsync(string sql, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(sql))
                throw new ArgumentException("Câu lệnh SQL không được để trống.", nameof(sql));

            using var ms = new MemoryStream();
            TdsProtocol.WriteAllHeaders(ms, _transactionDescriptor);
            byte[] sqlBytes = Encoding.Unicode.GetBytes(sql);
            ms.Write(sqlBytes, 0, sqlBytes.Length);

            return await SendAndReceiveAsync(TdsProtocol.PacketSqlBatch, ms.ToArray(), ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Thực thi câu lệnh SQL có tham số qua RPC <c>sp_executesql</c> (0x03) — chống SQL Injection tuyệt đối.
        /// Nếu danh sách tham số rỗng sẽ tự động gửi dạng SQL Batch nhẹ hơn.
        /// </summary>
        internal async Task<TdsExecutionResult> ExecuteParameterizedAsync(
            string sql,
            IReadOnlyList<SqlServerParameter>? parameters,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(sql))
                throw new ArgumentException("Câu lệnh SQL không được để trống.", nameof(sql));

            if (parameters is null || parameters.Count == 0)
                return await ExecuteBatchAsync(sql, ct).ConfigureAwait(false);

            byte[] rpcPayload = TdsTypeSystem.BuildRpcExecuteSqlPayload(sql, parameters, _transactionDescriptor);
            return await SendAndReceiveAsync(TdsProtocol.PacketRpcRequest, rpcPayload, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Bắt đầu một giao dịch SQL Server trên kết nối hiện tại.
        /// </summary>
        public async Task<SqlServerTransaction> BeginTransactionAsync(
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
            CancellationToken ct = default)
        {
            if (!IsOpen)
                await OpenAsync(ct).ConfigureAwait(false);

            string isoSql = isolationLevel switch
            {
                IsolationLevel.ReadUncommitted => "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; BEGIN TRANSACTION;",
                IsolationLevel.ReadCommitted => "SET TRANSACTION ISOLATION LEVEL READ COMMITTED; BEGIN TRANSACTION;",
                IsolationLevel.RepeatableRead => "SET TRANSACTION ISOLATION LEVEL REPEATABLE READ; BEGIN TRANSACTION;",
                IsolationLevel.Serializable => "SET TRANSACTION ISOLATION LEVEL SERIALIZABLE; BEGIN TRANSACTION;",
                IsolationLevel.Snapshot => "SET TRANSACTION ISOLATION LEVEL SNAPSHOT; BEGIN TRANSACTION;",
                _ => "BEGIN TRANSACTION;"
            };

            await ExecuteBatchAsync(isoSql, ct).ConfigureAwait(false);
            return new SqlServerTransaction(this);
        }

        /// <summary>Kiểm tra kết nối còn sống hay không bằng truy vấn nhẹ <c>SELECT 1</c>.</summary>
        public async Task<bool> PingAsync(CancellationToken ct = default)
        {
            try
            {
                if (!IsOpen) await OpenAsync(ct).ConfigureAwait(false);
                TdsExecutionResult res = await ExecuteBatchAsync("SELECT 1", ct).ConfigureAwait(false);
                return res.Errors.Count == 0;
            }
            catch
            {
                return false;
            }
        }

        private async Task<TdsExecutionResult> SendAndReceiveAsync(byte packetType, byte[] payload, CancellationToken ct)
        {
            ThrowIfDisposed();
            if (!IsOpen || _packetIo is null)
            {
                // Thay đổi: Kèm Trace và trạng thái socket để biết kết nối bị đóng ở bước nào thay vì thông báo chung chung.
                throw new InvalidOperationException(
                    $"Kết nối SQL Server chưa mở hoặc đã bị ngắt. [Trace: {TraceSummary} | {DescribeSocket()} | packetIo={(_packetIo is null ? "null" : "ok")}]");
            }

            await _ioLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                using var cmdCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                if (_options.CommandTimeoutSeconds > 0)
                    cmdCts.CancelAfter(TimeSpan.FromSeconds(_options.CommandTimeoutSeconds));

                bool reset = _needsResetOnNextCommand;
                _needsResetOnNextCommand = false;

                try
                {
                    await _packetIo.WriteMessageAsync(packetType, payload, reset, cmdCts.Token).ConfigureAwait(false);
                    byte[] respBytes = await _packetIo.ReadMessageAsync(cmdCts.Token).ConfigureAwait(false);
                    _lastUsedUtc = DateTime.UtcNow;

                    TdsExecutionResult result = TdsTokenParser.Parse(respBytes);
                    if (result.TransactionDescriptorChanged)
                        _transactionDescriptor = result.NewTransactionDescriptor;
                    if (result.NegotiatedPacketSize.HasValue)
                        _packetIo.SetPacketSize(result.NegotiatedPacketSize.Value);

                    if (result.Errors.Count > 0)
                        throw new SqlServerException(result.Errors);

                    return result;
                }
                catch (OperationCanceledException)
                {
                    // Khi hết CommandTimeout hoặc bị hủy: gửi gói Attention (0x06) để SQL Server dừng lệnh đang chạy
                    try
                    {
                        await _packetIo.SendAttentionAsync().ConfigureAwait(false);
                    }
                    catch
                    {
                        // Bỏ qua lỗi khi gửi Attention vì kết nối sẽ được đánh dấu hỏng
                    }

                    _isBroken = true;
                    if (!ct.IsCancellationRequested)
                        throw new TimeoutException($"Thực thi câu lệnh SQL vượt quá thời gian chờ ({_options.CommandTimeoutSeconds} giây).");
                    throw;
                }
                catch (SqlServerException)
                {
                    // Lỗi logic SQL (ví dụ vi phạm ràng buộc, sai cú pháp) không làm hỏng kết nối TCP
                    throw;
                }
                catch (Exception ex) when (ex is IOException or SocketException)
                {
                    // Sửa lỗi: Gắn rõ giai đoạn thực thi lệnh (Batch/RPC) và chuỗi Trace đã qua để chẩn đoán chính xác khi kết nối bị đóng.
                    _isBroken = true;
                    string cmdKind = packetType == TdsProtocol.PacketRpcRequest ? "ExecuteRpc" : "ExecuteBatch";
                    throw new SqlServerException(
                        $"[Giai đoạn: {cmdKind} | {_options.Host}:{ResolvedPort} | TLS={NegotiatedTlsProtocol ?? "none"} | Reset={reset} | Trace: {TraceSummary}] " +
                        $"Lỗi truyền dữ liệu tới SQL Server: {ex.Message}",
                        ex);
                }
                catch
                {
                    // Lỗi mạng / giải mã làm lệch luồng byte -> đánh dấu hỏng để không tái sử dụng trong pool
                    _isBroken = true;
                    throw;
                }
            }
            finally
            {
                _ioLock.Release();
            }
        }

        private void CloseUnderlying()
        {
            _isOpen = false;
            _transactionDescriptor = 0;
            try { _sslStream?.Dispose(); } catch { }
            try { _networkStream?.Dispose(); } catch { }
            try { _tcp?.Dispose(); } catch { }
            _sslStream = null;
            _networkStream = null;
            _tcp = null;
            _packetIo = null;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(SqlServerConnection));
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            CloseUnderlying();
            _ioLock.Dispose();
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
