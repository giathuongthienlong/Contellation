#if NET
using Core.Data.SqlClient.Connection;
using Core.Data.SqlClient.Parser;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace Core.Data.SqlClient.ManagedSni
{
    internal abstract class SniHandle
    {
        protected static readonly SslProtocols s_supportedProtocols = SslProtocols.None;

        protected static readonly List<SslApplicationProtocol> s_tdsProtocols = new List<SslApplicationProtocol>(1) { new(TdsEnums.TDS8_Protocol) };

        private static async Task AuthenticateAsClientAsync(SslStream sslStream, string serverNameIndication, X509CertificateCollection certificate, RemoteCertificateValidationCallback validationCallback, CancellationToken token)
        {
            SslClientAuthenticationOptions sslClientOptions = new()
            {
                TargetHost = serverNameIndication,
                ApplicationProtocols = s_tdsProtocols,
                ClientCertificates = certificate,
                RemoteCertificateValidationCallback = validationCallback
            };
            await sslStream.AuthenticateAsClientAsync(sslClientOptions, token).ConfigureAwait(false);
        }

        protected static void AuthenticateAsClient(SslStream sslStream, string targetServer, bool tlsFirst, RemoteCertificateValidationCallback validationCallback)
        {
            if (tlsFirst)
            {
                AuthenticateAsClientAsync(sslStream, targetServer, null, validationCallback, CancellationToken.None).ConfigureAwait(false).GetAwaiter().GetResult();
            }
            else
            {
                sslStream.AuthenticateAsClient(new SslClientAuthenticationOptions
                {
                    TargetHost = targetServer,
                    EnabledSslProtocols = s_supportedProtocols,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                    RemoteCertificateValidationCallback = validationCallback
                });
            }
        }

        public abstract void Dispose();

        public abstract void SetAsyncCallbacks(SniAsyncCallback receiveCallback, SniAsyncCallback sendCallback);

        public abstract void SetBufferSize(int bufferSize);

        public abstract uint Send(SniPacket packet);

        public abstract uint SendAsync(SniPacket packet);

        public abstract uint Receive(out SniPacket packet, int timeoutInMilliseconds);

        public abstract uint ReceiveAsync(ref SniPacket packet);

        public abstract uint EnableSsl(uint options, EncryptionInfoAccumulator encryptionInfo, CancellationToken cancellationToken);

        public abstract void DisableSsl();

        public abstract uint CheckConnection();

        public abstract uint Status { get; }

        public abstract Guid ConnectionId { get; }

        public virtual int ReserveHeaderSize => 0;

        public abstract SniPacket RentPacket(int headerSize, int dataSize);

        public abstract void ReturnPacket(SniPacket packet);

        public virtual SslProtocols ProtocolVersion { get; } = 0;

#if DEBUG
        public abstract void KillConnection();
#endif
    }
}

#endif