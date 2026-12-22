using Contellation.Genaral.Enums.Server;
using Contellation.Genaral.Enums.Server.SqlClient;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Core.Data.SqlClient
{
    internal class AzureAttestationEnclaveProvider : EnclaveProviderBase
    {
        #region Constants
        private const int DiffieHellmanKeySize = 384;
        private const int AzureBasedAttestationProtocolId = (int)SqlConnectionAttestationProtocol.AAS;
        private const int SigningKeyRetryInSec = 3;
        #endregion

        #region Members
        private readonly AzureAttestationTokenValidatorBinding _validator;

        private readonly TimeSpan _signingKeyRetryDelay;
        #endregion

        #region Constructors
        internal AzureAttestationEnclaveProvider()
            : this(null, TimeSpan.FromSeconds(SigningKeyRetryInSec))
        {
        }

        internal AzureAttestationEnclaveProvider(AzureAttestationTokenValidatorBinding validator, TimeSpan signingKeyRetryDelay)
        {
            _validator = validator;
            _signingKeyRetryDelay = signingKeyRetryDelay;
        }
        #endregion

        #region Internal methods
        internal override void GetEnclaveSession(EnclaveSessionParameters enclaveSessionParameters, bool generateCustomData, bool isRetry, out SqlEnclaveSession sqlEnclaveSession, out long counter, out byte[] customData, out int customDataLength)
        {
            GetEnclaveSessionHelper(enclaveSessionParameters, generateCustomData, isRetry, out sqlEnclaveSession, out counter, out customData, out customDataLength);
        }

        internal override SqlEnclaveAttestationParameters GetAttestationParameters(string attestationUrl, byte[] customData, int customDataLength)
        {
            ECDiffieHellman clientDHKey = KeyConverter.CreateECDiffieHellman(DiffieHellmanKeySize);
            byte[] attestationParam = PrepareAttestationParameters(attestationUrl, customData, customDataLength);
            return new SqlEnclaveAttestationParameters(AzureBasedAttestationProtocolId, attestationParam, clientDHKey);
        }

        internal override void CreateEnclaveSession(byte[] attestationInfo, ECDiffieHellman clientDHKey, EnclaveSessionParameters enclaveSessionParameters, byte[] customData, int customDataLength, out SqlEnclaveSession sqlEnclaveSession, out long counter)
        {
            sqlEnclaveSession = null;
            counter = 0;
            try
            {
                ThreadRetryCache.Remove(Thread.CurrentThread.ManagedThreadId.ToString());
                sqlEnclaveSession = GetEnclaveSessionFromCache(enclaveSessionParameters, out counter);
                if (sqlEnclaveSession == null)
                {
                    if (!string.IsNullOrEmpty(enclaveSessionParameters.AttestationUrl) && customData != null && customDataLength > 0)
                    {
                        byte[] nonce = customData;

                        AzureAttestationInfo attestInfo = new AzureAttestationInfo(attestationInfo);

                        VerifyAzureAttestationInfo(enclaveSessionParameters.AttestationUrl, attestInfo.EnclaveType, attestInfo.AttestationToken.AttestationToken, attestInfo.Identity, nonce);

                        byte[] sharedSecret = GetSharedSecret(attestInfo.Identity, nonce, attestInfo.EnclaveType, attestInfo.EnclaveDHInfo, clientDHKey);

                        // add session to cache
                        sqlEnclaveSession = AddEnclaveSessionToCache(enclaveSessionParameters, sharedSecret, attestInfo.SessionId, out counter);
                    }
                    else
                    {
                        throw SQL.AttestationFailed(Strings.FailToCreateEnclaveSession);
                    }
                }
            }
            finally
            {
                UpdateEnclaveSessionLockStatus(sqlEnclaveSession);
            }
        }

        internal override void InvalidateEnclaveSession(EnclaveSessionParameters enclaveSessionParameters, SqlEnclaveSession enclaveSessionToInvalidate)
        {
            InvalidateEnclaveSessionHelper(enclaveSessionParameters, enclaveSessionToInvalidate);
        }

        protected override bool GeneratesNonceForAttestation => true;

        protected override async Task<(SqlEnclaveSession SqlEnclaveSession, long Counter)> CreateEnclaveSessionCoreAsync(
            byte[] attestationInfo,
            ECDiffieHellman clientDHKey,
            EnclaveSessionParameters enclaveSessionParameters,
            byte[] customData,
            int customDataLength,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(enclaveSessionParameters.AttestationUrl) || customData == null || customDataLength <= 0)
            {
                throw SQL.AttestationFailed(Strings.FailToCreateEnclaveSession);
            }

            byte[] nonce = customData;

            AzureAttestationInfo attestInfo = new AzureAttestationInfo(attestationInfo);

            await VerifyAzureAttestationInfoAsync(
                enclaveSessionParameters.AttestationUrl,
                attestInfo.EnclaveType,
                attestInfo.AttestationToken.AttestationToken,
                attestInfo.Identity,
                nonce,
                cancellationToken).ConfigureAwait(false);

            byte[] sharedSecret = GetSharedSecret(attestInfo.Identity, nonce, attestInfo.EnclaveType, attestInfo.EnclaveDHInfo, clientDHKey);

            SqlEnclaveSession sqlEnclaveSession =
                AddEnclaveSessionToCache(enclaveSessionParameters, sharedSecret, attestInfo.SessionId, out long counter);

            return (sqlEnclaveSession, counter);
        }
        #endregion

        #region Internal Class

        internal class AzureAttestationInfo
        {
            public uint TotalSize { get; set; }

            public EnclavePublicKey Identity { get; set; }

            public AzureAttestationToken AttestationToken { get; set; }

            public long SessionId { get; set; }

            public EnclaveType EnclaveType { get; set; }

            public EnclaveDiffieHellmanInfo EnclaveDHInfo { get; set; }

            public AzureAttestationInfo(byte[] attestationInfo)
            {
                try
                {
                    int offset = 0;

                    TotalSize = BitConverter.ToUInt32(attestationInfo, offset);
                    offset += sizeof(uint);

                    int identitySize = BitConverter.ToInt32(attestationInfo, offset);
                    offset += sizeof(uint);

                    int attestationTokenSize = BitConverter.ToInt32(attestationInfo, offset);
                    offset += sizeof(uint);

                    int enclaveType = BitConverter.ToInt32(attestationInfo, offset);
                    EnclaveType = (EnclaveType)enclaveType;
                    offset += sizeof(uint);

                    byte[] identityBuffer = EnclaveHelpers.TakeBytesAndAdvance(attestationInfo, ref offset, identitySize);
                    Identity = new EnclavePublicKey(identityBuffer);

                    // Get Azure attestation token
                    byte[] attestationTokenBuffer = EnclaveHelpers.TakeBytesAndAdvance(attestationInfo, ref offset, attestationTokenSize);
                    AttestationToken = new AzureAttestationToken(attestationTokenBuffer);

                    uint secureSessionInfoResponseSize = BitConverter.ToUInt32(attestationInfo, offset);
                    offset += sizeof(uint);

                    SessionId = BitConverter.ToInt64(attestationInfo, offset);
                    offset += sizeof(long);

                    EnclaveDHInfo = new EnclaveDiffieHellmanInfo(attestationInfo, offset);
                    offset += EnclaveDHInfo.Size;

                    Debug.Assert(offset == attestationInfo.Length);
                }
                catch (Exception exception)
                {
                    throw SQL.AttestationFailed(string.Format(Strings.FailToParseAttestationInfo, exception.Message));
                }
            }
        }

        internal class AzureAttestationToken
        {
            public string AttestationToken { get; set; }

            public AzureAttestationToken(byte[] payload)
            {
                string jwt = System.Text.Encoding.Default.GetString(payload);
                AttestationToken = jwt.Trim().Trim('"');
            }
        }
        #endregion Internal Class

        #region Private helpers
        internal byte[] PrepareAttestationParameters(string attestationUrl, byte[] attestNonce, int attestNonceLength)
        {
            if (!string.IsNullOrEmpty(attestationUrl) && attestNonce != null && attestNonceLength > 0)
            {
                string attestationUrlLocal = attestationUrl + char.MinValue;
                byte[] serializedAttestationUrl = Encoding.Unicode.GetBytes(attestationUrlLocal);
                byte[] serializedAttestationUrlLength = BitConverter.GetBytes(serializedAttestationUrl.Length);

                byte[] serializedNonce = attestNonce;
                byte[] serializedNonceLength = BitConverter.GetBytes(attestNonceLength);

                int totalDataSize = serializedAttestationUrl.Length + serializedAttestationUrlLength.Length + serializedNonce.Length + serializedNonceLength.Length;

                int dataCopied = 0;
                byte[] attestationParam = new byte[totalDataSize];

                Buffer.BlockCopy(serializedAttestationUrlLength, 0, attestationParam, dataCopied, serializedAttestationUrlLength.Length);
                dataCopied += serializedAttestationUrlLength.Length;

                Buffer.BlockCopy(serializedAttestationUrl, 0, attestationParam, dataCopied, serializedAttestationUrl.Length);
                dataCopied += serializedAttestationUrl.Length;

                // copy the nonce and nonce length
                Buffer.BlockCopy(serializedNonceLength, 0, attestationParam, dataCopied, serializedNonceLength.Length);
                dataCopied += serializedNonceLength.Length;

                Buffer.BlockCopy(serializedNonce, 0, attestationParam, dataCopied, serializedNonce.Length);
                dataCopied += serializedNonce.Length;

                return attestationParam;
            }
            else
            {
                throw SQL.AttestationFailed(Strings.FailToCreateEnclaveSession);
            }
        }

        internal void VerifyAzureAttestationInfo(string attestationUrl, EnclaveType enclaveType, string attestationToken, EnclavePublicKey enclavePublicKey, byte[] nonce)
        {
            AzureAttestationTokenValidatorBinding validator = GetTokenValidator();
            string attestationInstanceUrl = GetAttestationInstanceUrl(attestationUrl);

            bool forceRefreshSigningKeys = false;
            while (true)
            {
                int status = validator.ValidateToken(attestationToken, attestationInstanceUrl, forceRefreshSigningKeys, out Exception error);
                if (status == AzureAttestationTokenValidatorBinding.TokenValid)
                {
                    break;
                }

                string exceptionMessage = ThrowIfNotRetryable(status, error);

                Thread.Sleep(_signingKeyRetryDelay);

                if (forceRefreshSigningKeys)
                {
                    throw SQL.AttestationFailed(string.Format(Strings.AttestationTokenSignatureValidationFailed, exceptionMessage));
                }

                forceRefreshSigningKeys = true;
            }

            ValidateAttestationClaims(validator, enclaveType, attestationToken, enclavePublicKey, nonce);
        }

        internal async Task VerifyAzureAttestationInfoAsync(
            string attestationUrl,
            EnclaveType enclaveType,
            string attestationToken,
            EnclavePublicKey enclavePublicKey,
            byte[] nonce,
            CancellationToken cancellationToken)
        {
            AzureAttestationTokenValidatorBinding validator = GetTokenValidator();
            string attestationInstanceUrl = GetAttestationInstanceUrl(attestationUrl);

            bool forceRefreshSigningKeys = false;
            while (true)
            {
                Tuple<int, Exception> result =
                    await validator.ValidateTokenAsync(attestationToken, attestationInstanceUrl, forceRefreshSigningKeys, cancellationToken)
                        .ConfigureAwait(false);
                if (result.Item1 == AzureAttestationTokenValidatorBinding.TokenValid)
                {
                    break;
                }

                string exceptionMessage = ThrowIfNotRetryable(result.Item1, result.Item2);

                await Task.Delay(_signingKeyRetryDelay, cancellationToken).ConfigureAwait(false);

                if (forceRefreshSigningKeys)
                {
                    throw SQL.AttestationFailed(string.Format(Strings.AttestationTokenSignatureValidationFailed, exceptionMessage));
                }

                forceRefreshSigningKeys = true;
            }

            ValidateAttestationClaims(validator, enclaveType, attestationToken, enclavePublicKey, nonce);
        }

        private AzureAttestationTokenValidatorBinding GetTokenValidator()
        {
            return _validator ?? AzureAttestationTokenValidatorBinding.Instance ?? throw SQL.AzureAttestationExtensionNotFound();
        }

        private static string ThrowIfNotRetryable(int status, Exception error)
        {
            string innerMostMessage = error is null ? string.Empty : GetInnerMostExceptionMessage(error);
            switch (status)
            {
                case AzureAttestationTokenValidatorBinding.TokenValidationFailed:
                    return innerMostMessage;

                case AzureAttestationTokenValidatorBinding.TokenExpired:
                    throw SQL.AttestationFailed(Strings.ExpiredAttestationToken, error);

                case AzureAttestationTokenValidatorBinding.SigningKeysUnavailable:
                    throw SQL.AttestationFailed(string.Format(Strings.GetAttestationTokenSigningKeysFailed, innerMostMessage), error);

                default:
                    throw SQL.AttestationFailed(string.Format(Strings.InvalidAttestationToken, innerMostMessage));
            }
        }

        private static string GetInnerMostExceptionMessage(Exception exception)
        {
            Exception exLocal = exception;
            while (exLocal.InnerException != null)
            {
                exLocal = exLocal.InnerException;
            }

            return exLocal.Message;
        }

        private string GetAttestationInstanceUrl(string attestationUrl)
        {
            Uri attestationUri = new Uri(attestationUrl);
            return attestationUri.GetLeftPart(UriPartial.Authority);
        }

        private byte[] ComputeSHA256(byte[] data)
        {
            byte[] result = null;
            try
            {
                using (SHA256 sha256 = SHA256.Create())
                {
                    result = sha256.ComputeHash(data);
                }
            }
            catch (Exception argumentException)
            {
                throw SQL.AttestationFailed(Strings.InvalidArgumentToSHA256, argumentException);
            }
            return result;
        }

        private void ValidateAttestationClaims(AzureAttestationTokenValidatorBinding validator, EnclaveType enclaveType, string attestationToken, EnclavePublicKey enclavePublicKey, byte[] nonce)
        {
            Dictionary<string, string> claims;
            try
            {
                claims = validator.ReadClaims(attestationToken);
            }
            catch (ArgumentException argumentException)
            {
                throw SQL.AttestationFailed(string.Format(Strings.FailToParseAttestationToken, argumentException.Message));
            }

            ValidateClaim(claims, "aas-ehd", enclavePublicKey.PublicKey);

            if (enclaveType == EnclaveType.Vbs)
            {
                ValidateClaim(claims, "rp_data", nonce);
            }
        }

        private void ValidateClaim(Dictionary<string, string> claims, string claimName, byte[] actualData)
        {
            string claimData;
            bool hasClaim = claims.TryGetValue(claimName, out claimData);
            if (!hasClaim)
            {
                throw SQL.AttestationFailed(string.Format(Strings.MissingClaimInAttestationToken, claimName));
            }

            string encodedActualData = string.Empty;
            try
            {
                encodedActualData = Base64UrlEncode(actualData);
            }
            catch (Exception)
            {
                throw SQL.AttestationFailed(Strings.InvalidArgumentToBase64UrlDecoder);
            }

            bool hasValidClaim = string.Equals(encodedActualData, claimData, StringComparison.Ordinal);
            if (!hasValidClaim)
            {
                throw SQL.AttestationFailed(string.Format(Strings.InvalidClaimInAttestationToken, claimName, claimData));
            }
        }

        internal static string Base64UrlEncode(byte[] data)
        {
            return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private byte[] GetSharedSecret(EnclavePublicKey enclavePublicKey, byte[] nonce, EnclaveType enclaveType, EnclaveDiffieHellmanInfo enclaveDHInfo, ECDiffieHellman clientDHKey)
        {
            byte[] enclaveRsaPublicKey = enclavePublicKey.PublicKey;

            if (enclaveType == EnclaveType.Sgx)
            {
                for (int iterator = 0; iterator < enclaveRsaPublicKey.Length; iterator++)
                {
                    enclaveRsaPublicKey[iterator] = (byte)(enclaveRsaPublicKey[iterator] ^ nonce[iterator % nonce.Length]);
                }
            }

            using (RSA rsa = KeyConverter.CreateRSAFromPublicKeyBlob(enclaveRsaPublicKey))
            {
                if (!rsa.VerifyData(enclaveDHInfo.PublicKey, enclaveDHInfo.PublicKeySignature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                {
                    throw new ArgumentException(Strings.GetSharedSecretFailed);
                }
            }

            using (ECDiffieHellman enclaveDHKey = KeyConverter.CreateECDiffieHellmanFromPublicKeyBlob(enclaveDHInfo.PublicKey))
            {
                return KeyConverter.DeriveKey(clientDHKey, enclaveDHKey.PublicKey);
            }
        }
        #endregion
    }
}
