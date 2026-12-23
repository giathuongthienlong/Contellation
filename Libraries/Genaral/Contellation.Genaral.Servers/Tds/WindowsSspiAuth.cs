// Thêm mới: Xác thực Windows Authentication (Integrated Security / Trusted_Connection) bằng SSPI Negotiate
// gọi trực tiếp thư viện hệ thống secur32.dll của Windows (0 thư viện ngoài, 0 mã unsafe).
using System.ComponentModel;
using System.Net;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Quản lý phiên xác thực Windows SSPI (<c>Negotiate</c> — tự động chọn Kerberos hoặc NTLM)
    /// cho đăng nhập SQL Server bằng tài khoản Windows hiện tại.
    /// </summary>
    internal sealed class WindowsSspiAuth : IDisposable
    {
        private const int SecpkgCredOutbound = 2;
        private const int SecurityNetworkDrep = 0x00000000;
        private const int SecbufferVersion = 0;
        private const int SecbufferToken = 2;

        // Cờ yêu cầu chuẩn cho kết nối SQL Server: Connection | MutualAuth | ReplayDetect | SequenceDetect | AllocateMemory
        private const int IscReqFlags = 0x00000800 | 0x00000002 | 0x00000004 | 0x00000008 | 0x00000100;

        private const int SecEOk = 0x00000000;
        private const int SecIContinueNeeded = 0x00090312;
        private const int SecICompleteNeeded = 0x00090313;
        private const int SecICompleteAndContinue = 0x00090314;

        private readonly string _targetSpn;
        private SecHandle _credHandle;
        private SecHandle _ctxHandle;
        private bool _hasCred;
        private bool _hasCtx;
        private bool _disposed;

        /// <summary>Cho biết quá trình trao đổi token SSPI đã hoàn tất hay chưa.</summary>
        public bool IsComplete { get; private set; }

        /// <summary>
        /// Khởi tạo phiên SSPI Negotiate cho máy chủ SQL Server đích.
        /// </summary>
        public WindowsSspiAuth(string host, int port, string? instanceName)
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException(
                    "Windows Authentication (Integrated Security / Trusted_Connection) chỉ được hỗ trợ trên hệ điều hành Windows.");
            }

            _targetSpn = BuildSpn(host, port, instanceName);

            int status = AcquireCredentialsHandleW(
                null,
                "Negotiate",
                SecpkgCredOutbound,
                IntPtr.Zero,
                IntPtr.Zero,
                IntPtr.Zero,
                IntPtr.Zero,
                out _credHandle,
                out _);

            if (status != SecEOk)
            {
                throw new SqlServerException(
                    $"Không thể lấy thông tin xác thực Windows hiện tại (AcquireCredentialsHandleW lỗi 0x{status:X8}).",
                    new Win32Exception(status));
            }

            _hasCred = true;
        }

        /// <summary>
        /// Sinh token SSPI gửi lên SQL Server:
        /// lần đầu truyền <paramref name="serverChallenge"/> = <c>null</c> (để nhúng vào gói LOGIN7);
        /// các lần tiếp theo truyền token thử thách nhận từ gói SSPI (0xED) của máy chủ.
        /// </summary>
        public byte[] GetOutgoingBlob(byte[]? serverChallenge)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(WindowsSspiAuth));

            IntPtr inTokenPtr = IntPtr.Zero;
            IntPtr inSecBufPtr = IntPtr.Zero;
            IntPtr outSecBufPtr = IntPtr.Zero;
            IntPtr allocatedOutToken = IntPtr.Zero;

            try
            {
                // Chuẩn bị bộ đệm đầu ra (secur32.dll tự cấp phát nhờ cờ ISC_REQ_ALLOCATE_MEMORY)
                var outBuf = new SecBuffer
                {
                    cbBuffer = 0,
                    BufferType = SecbufferToken,
                    pvBuffer = IntPtr.Zero
                };

                outSecBufPtr = Marshal.AllocHGlobal(Marshal.SizeOf<SecBuffer>());
                Marshal.StructureToPtr(outBuf, outSecBufPtr, fDeleteOld: false);

                var outDesc = new SecBufferDesc
                {
                    ulVersion = SecbufferVersion,
                    cBuffers = 1,
                    pBuffers = outSecBufPtr
                };

                int status;
                if (!_hasCtx)
                {
                    status = InitializeSecurityContextFirstW(
                        ref _credHandle,
                        IntPtr.Zero,
                        _targetSpn,
                        IscReqFlags,
                        0,
                        SecurityNetworkDrep,
                        IntPtr.Zero,
                        0,
                        out _ctxHandle,
                        ref outDesc,
                        out _,
                        out _);
                    _hasCtx = _ctxHandle.IsSet;
                }
                else
                {
                    byte[] challenge = serverChallenge ?? Array.Empty<byte>();
                    inTokenPtr = challenge.Length > 0 ? Marshal.AllocHGlobal(challenge.Length) : IntPtr.Zero;
                    if (challenge.Length > 0)
                        Marshal.Copy(challenge, 0, inTokenPtr, challenge.Length);

                    var inBuf = new SecBuffer
                    {
                        cbBuffer = challenge.Length,
                        BufferType = SecbufferToken,
                        pvBuffer = inTokenPtr
                    };

                    inSecBufPtr = Marshal.AllocHGlobal(Marshal.SizeOf<SecBuffer>());
                    Marshal.StructureToPtr(inBuf, inSecBufPtr, fDeleteOld: false);

                    var inDesc = new SecBufferDesc
                    {
                        ulVersion = SecbufferVersion,
                        cBuffers = 1,
                        pBuffers = inSecBufPtr
                    };

                    status = InitializeSecurityContextNextW(
                        ref _credHandle,
                        ref _ctxHandle,
                        _targetSpn,
                        IscReqFlags,
                        0,
                        SecurityNetworkDrep,
                        ref inDesc,
                        0,
                        out _ctxHandle,
                        ref outDesc,
                        out _,
                        out _);
                }

                if (status is SecICompleteNeeded or SecICompleteAndContinue)
                {
                    int compStatus = CompleteAuthToken(ref _ctxHandle, ref outDesc);
                    if (compStatus != SecEOk)
                    {
                        throw new SqlServerException(
                            $"Hoàn tất token Windows Authentication thất bại (CompleteAuthToken lỗi 0x{compStatus:X8}).",
                            new Win32Exception(compStatus));
                    }
                }

                if (status is not (SecEOk or SecIContinueNeeded or SecICompleteNeeded or SecICompleteAndContinue))
                {
                    throw new SqlServerException(
                        $"Xác thực Windows Authentication (SSPI) thất bại với mã lỗi 0x{status:X8}.",
                        new Win32Exception(status));
                }

                IsComplete = status is SecEOk or SecICompleteNeeded;

                SecBuffer resultBuf = Marshal.PtrToStructure<SecBuffer>(outSecBufPtr);
                allocatedOutToken = resultBuf.pvBuffer;

                if (allocatedOutToken == IntPtr.Zero || resultBuf.cbBuffer <= 0)
                    return Array.Empty<byte>();

                byte[] result = new byte[resultBuf.cbBuffer];
                Marshal.Copy(allocatedOutToken, result, 0, resultBuf.cbBuffer);
                return result;
            }
            finally
            {
                // Luôn giải phóng toàn bộ bộ nhớ không quản lý để tránh rò rỉ
                if (allocatedOutToken != IntPtr.Zero) FreeContextBuffer(allocatedOutToken);
                if (outSecBufPtr != IntPtr.Zero) Marshal.FreeHGlobal(outSecBufPtr);
                if (inSecBufPtr != IntPtr.Zero) Marshal.FreeHGlobal(inSecBufPtr);
                if (inTokenPtr != IntPtr.Zero) Marshal.FreeHGlobal(inTokenPtr);
            }
        }

        /// <summary>
        /// Tạo Service Principal Name (SPN) theo chuẩn SQL Server: <c>MSSQLSvc/fqdn:port</c> (hoặc <c>:instance</c>).
        /// Khi chạy cục bộ/workgroup, Negotiate tự động chuyển sang NTLM an toàn.
        /// </summary>
        private static string BuildSpn(string host, int port, string? instanceName)
        {
            string resolvedHost = host;
            try
            {
                if (host is "127.0.0.1" or "::1" or "localhost")
                    resolvedHost = Dns.GetHostName();
                else
                    resolvedHost = Dns.GetHostEntry(host).HostName;
            }
            catch
            {
                // Nếu DNS không phân giải ngược được, giữ nguyên host ban đầu
            }

            string suffix = !string.IsNullOrEmpty(instanceName) && !instanceName.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                ? instanceName
                : port.ToString(System.Globalization.CultureInfo.InvariantCulture);

            return $"MSSQLSvc/{resolvedHost}:{suffix}";
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_hasCtx)
            {
                try { DeleteSecurityContext(ref _ctxHandle); } catch { }
                _hasCtx = false;
            }

            if (_hasCred)
            {
                try { FreeCredentialsHandle(ref _credHandle); } catch { }
                _hasCred = false;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SecHandle
        {
            public IntPtr DwLower;
            public IntPtr DwUpper;
            public bool IsSet => DwLower != IntPtr.Zero || DwUpper != IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SecBuffer
        {
            public int cbBuffer;
            public int BufferType;
            public IntPtr pvBuffer;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SecBufferDesc
        {
            public int ulVersion;
            public int cBuffers;
            public IntPtr pBuffers;
        }

        [DllImport("secur32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int AcquireCredentialsHandleW(
            string? pszPrincipal,
            string pszPackage,
            int fCredentialUse,
            IntPtr pvLogonID,
            IntPtr pAuthData,
            IntPtr pGetKeyFn,
            IntPtr pvGetKeyArgument,
            out SecHandle phCredential,
            out long ptsExpiry);

        [DllImport("secur32.dll", EntryPoint = "InitializeSecurityContextW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int InitializeSecurityContextFirstW(
            ref SecHandle phCredential,
            IntPtr phContext,
            string? pszTargetName,
            int fContextReq,
            int reserved1,
            int targetDataRep,
            IntPtr pInput,
            int reserved2,
            out SecHandle phNewContext,
            ref SecBufferDesc pOutput,
            out int pfContextAttr,
            out long ptsExpiry);

        [DllImport("secur32.dll", EntryPoint = "InitializeSecurityContextW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int InitializeSecurityContextNextW(
            ref SecHandle phCredential,
            ref SecHandle phContext,
            string? pszTargetName,
            int fContextReq,
            int reserved1,
            int targetDataRep,
            ref SecBufferDesc pInput,
            int reserved2,
            out SecHandle phNewContext,
            ref SecBufferDesc pOutput,
            out int pfContextAttr,
            out long ptsExpiry);

        [DllImport("secur32.dll", ExactSpelling = true)]
        private static extern int CompleteAuthToken(ref SecHandle phContext, ref SecBufferDesc pToken);

        [DllImport("secur32.dll", ExactSpelling = true)]
        private static extern int DeleteSecurityContext(ref SecHandle phContext);

        [DllImport("secur32.dll", ExactSpelling = true)]
        private static extern int FreeCredentialsHandle(ref SecHandle phCredential);

        [DllImport("secur32.dll", ExactSpelling = true)]
        private static extern int FreeContextBuffer(IntPtr pvContextBuffer);
    }
}
