using Contellation.Genaral.Enums.Server;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Core.Data.SqlClient
{
    public sealed class SqlConnectionEncryptionInfo
    {
        internal static SqlConnectionEncryptionInfo Empty { get; } = new();

        private readonly ReadOnlyMemory<byte>? _presentedServerCertificate;

        private SqlConnectionEncryptionInfo()
        {
        }

        internal SqlConnectionEncryptionInfo(
            SqlConnectionEncryptionMode? negotiatedEncryptionMode,
            SslProtocols? negotiatedEncryptionProtocol,
            ReadOnlyMemory<byte>? presentedServerCertificate,
            SqlServerCertificateValidationErrors? validationErrors,
            X509ChainStatusFlags? chainStatus,
#if NET
            TlsCipherSuite? negotiatedCipherSuite = null)
#else
            int? negotiatedCipherSuite = null)
#endif
        {
#if NET
            NegotiatedCipherSuite = negotiatedCipherSuite;
            NegotiatedCipherSuiteId = (int?)negotiatedCipherSuite;
#else
            if (negotiatedCipherSuite is < 0 or > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(negotiatedCipherSuite),
                    negotiatedCipherSuite,
                    "A TLS cipher suite identifier must be in the range 0 to 0xFFFF.");
            }

            NegotiatedCipherSuiteId = negotiatedCipherSuite;
#endif
            NegotiatedEncryptionMode = negotiatedEncryptionMode;
            NegotiatedEncryptionProtocol = negotiatedEncryptionProtocol;
            if (presentedServerCertificate is { IsEmpty: false })
            {
                _presentedServerCertificate = presentedServerCertificate;
            }
            ValidationErrors = validationErrors;
            ChainStatus = chainStatus;
        }

        /// <include file='../../../../../../doc/snippets/Microsoft.Data.SqlClient/SqlConnectionEncryptionInfo.xml' path='docs/members[@name="SqlConnectionEncryptionInfo"]/ChainStatus/*' />
        public X509ChainStatusFlags? ChainStatus { get; }

#if NET
        [CLSCompliant(false)]
        public TlsCipherSuite? NegotiatedCipherSuite { get; }
#endif

        public int? NegotiatedCipherSuiteId { get; }

        public SqlConnectionEncryptionMode? NegotiatedEncryptionMode { get; }

        public SslProtocols? NegotiatedEncryptionProtocol { get; }

        public SqlServerCertificateValidationErrors? ValidationErrors { get; }

        public X509Certificate2? GetServerCertificate()
        {
            if (_presentedServerCertificate is not { } derBytes)
            {
                return null;
            }

            try
            {
                return X509CertificateLoader.LoadCertificate(derBytes.Span);
            }
            catch (CryptographicException)
            {
                // Diagnostics only: bytes that cannot be parsed are reported as unavailable.
                return null;
            }
        }

        internal ReadOnlyMemory<byte>? PresentedServerCertificateRawData => _presentedServerCertificate;

        internal bool IsEmpty =>
            NegotiatedEncryptionMode is null &&
            NegotiatedEncryptionProtocol is null &&
            NegotiatedCipherSuiteId is null &&
            _presentedServerCertificate is null &&
            ValidationErrors is null &&
            ChainStatus is null;
    }
}
