#if NET
using Contellation.Genaral.Enums.Server;
using System.Net.Security;
#endif
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace Core.Data.SqlClient.Connection
{
    internal sealed class EncryptionInfoAccumulator
    {
        internal const int MaxServerCertificateDerBytesSize = 64 * 1024;

        public X509ChainStatusFlags? ChainStatus { get; set; }

#if NET
        public TlsCipherSuite? CipherSuite
        {
            get;
            set
            {
                if (value == TlsCipherSuite.TLS_NULL_WITH_NULL_NULL)
                {
                    value = null;
                }

                field = value;
            }
        }
#else
        public int? CipherSuite
        {
            get;
            set
            {
                if (value == 0)
                {
                    field = null;
                }
                else if (value is null or (> 0 and <= ushort.MaxValue))
                {
                    field = value;
                }
            }
        }
#endif

        public bool HasValues =>
            Mode is not null ||
            Protocol is not null ||
            CipherSuite is not null ||
            ServerCertificateDerBytes is not null ||
            ValidationErrors is not null ||
            ChainStatus is not null;

        public SqlConnectionEncryptionMode? Mode { get; set; }

        public SslProtocols? Protocol
        {
            get;
            set => field = value == SslProtocols.None ? null : value;
        }

        public ReadOnlyMemory<byte>? ServerCertificateDerBytes
        {
            get;
            set => field =
                value is { } derBytes && IsReportableServerCertificateSize(derBytes.Length)
                    ? new ReadOnlyMemory<byte>(derBytes.ToArray())
                    : (ReadOnlyMemory<byte>?)null;
        }

        internal static bool IsReportableServerCertificateSize(int length) =>
            length > 0 && length <= MaxServerCertificateDerBytesSize;

        public SqlServerCertificateValidationErrors? ValidationErrors { get; set; }

        public void Reset()
        {
            Mode = null;
            Protocol = null;
            CipherSuite = null;
            ServerCertificateDerBytes = null;
            ValidationErrors = null;
            ChainStatus = null;
        }

        public SqlConnectionEncryptionInfo ToSnapshot() =>
            HasValues
                ? new SqlConnectionEncryptionInfo(
                    negotiatedEncryptionMode: Mode,
                    negotiatedEncryptionProtocol: Protocol,
                    presentedServerCertificate: ServerCertificateDerBytes,
                    validationErrors: ValidationErrors,
                    chainStatus: ChainStatus,
                    negotiatedCipherSuite: CipherSuite)
                : SqlConnectionEncryptionInfo.Empty;
    }
}
