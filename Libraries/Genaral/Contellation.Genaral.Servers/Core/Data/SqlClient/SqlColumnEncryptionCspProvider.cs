using Contellation.Genaral.Structs.Servers;
using Microsoft.Win32;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Core.Data.SqlClient
{
    public class SqlColumnEncryptionCspProvider : SqlColumnEncryptionKeyStoreProvider
    {
        public const string ProviderName = @"MSSQL_CSP_PROVIDER";

        internal const string MasterKeyType = @"asymmetric key";

        internal const string KeyPathReference = @"Microsoft Cryptographic Service Provider (CSP)";

        private const string RSAEncryptionAlgorithmWithOAEP = @"RSA_OAEP";

        private static void ValidateEncryptionAlgorithm([NotNull] string? encryptionAlgorithm, bool isSystemOp)
        {
            // This validates that the encryption algorithm is RSA_OAEP
            if (encryptionAlgorithm is null)
            {
                throw SQL.NullKeyEncryptionAlgorithm(isSystemOp);
            }

            if (!string.Equals(encryptionAlgorithm, RSAEncryptionAlgorithmWithOAEP, StringComparison.OrdinalIgnoreCase))
            {
                throw SQL.InvalidKeyEncryptionAlgorithm(encryptionAlgorithm, RSAEncryptionAlgorithmWithOAEP, isSystemOp);
            }
        }

        private static void ValidateNonEmptyCSPKeyPath([NotNull] string? masterKeyPath, bool isSystemOp)
        {
            if (masterKeyPath is null)
            {
                throw SQL.NullCspKeyPath(isSystemOp);
            }

            if (string.IsNullOrWhiteSpace(masterKeyPath))
            {
                throw SQL.InvalidCspPath(masterKeyPath, isSystemOp);
            }
        }

        private static RSACryptoServiceProvider CreateRSACryptoProvider(string keyPath, bool isSystemOp)
        {
            // Get CNGProvider and the KeyID
            GetCspProviderAndKeyName(keyPath, isSystemOp, out string cspProviderName, out string keyName);

            // Verify the existence of CSP and then get the provider type
            int providerType = GetProviderType(cspProviderName, keyPath, isSystemOp);

            // Create a new instance of CspParameters for an RSA container.
            CspParameters cspParams = new(providerType, cspProviderName, keyName) { Flags = CspProviderFlags.UseExistingKey };
            const int KEYSETDOESNOTEXIST = -2146893802;

            try
            {
                // Create a new instance of RSACryptoServiceProvider
                return new RSACryptoServiceProvider(cspParams);
            }
            catch (CryptographicException e) when (e.HResult == KEYSETDOESNOTEXIST)
            {
                // Key does not exist
                throw SQL.InvalidCspKeyIdentifier(keyName, keyPath, isSystemOp);
            }
        }

        private static void GetCspProviderAndKeyName(string keyPath, bool isSystemOp, out string cspProviderName, out string keyIdentifier)
        {
            int indexOfSlash = keyPath.IndexOf('/');

            if (indexOfSlash == -1)
            {
                throw SQL.InvalidCspPath(keyPath, isSystemOp);
            }
            else if (indexOfSlash == 0)
            {
                throw SQL.EmptyCspName(keyPath, isSystemOp);
            }
            else if (indexOfSlash == keyPath.Length - 1)
            {
                throw SQL.EmptyCspKeyId(keyPath, isSystemOp);
            }

            cspProviderName = keyPath.Substring(0, indexOfSlash);
            keyIdentifier = keyPath.Substring(indexOfSlash + 1);
        }

        private static int GetProviderType(string providerName, string keyPath, bool isSystemOp)
        {
            using RegistryKey key = Registry.LocalMachine.OpenSubKey(@$"SOFTWARE\Microsoft\Cryptography\Defaults\Provider\{providerName}")
                ?? throw SQL.InvalidCspName(providerName, keyPath, isSystemOp);

            return (int)(key.GetValue(@"Type")
                ?? throw SQL.InvalidCspName(providerName, keyPath, isSystemOp));
        }

        public override byte[] DecryptColumnEncryptionKey(string? masterKeyPath, string? encryptionAlgorithm, byte[]? encryptedColumnEncryptionKey)
        {
            if (!OsConstants.IsWindows)
            {
                throw new PlatformNotSupportedException();
            }

            // Validate the input parameters
            ValidateNonEmptyCSPKeyPath(masterKeyPath, isSystemOp: true);

            if (encryptedColumnEncryptionKey is null)
            {
                throw SQL.NullEncryptedColumnEncryptionKey();
            }

            if (encryptedColumnEncryptionKey.Length == 0)
            {
                throw SQL.EmptyEncryptedColumnEncryptionKey();
            }

            // Validate encryptionAlgorithm
            ValidateEncryptionAlgorithm(encryptionAlgorithm, isSystemOp: true);

            // Create RSA Provider with the given CSP name and key name
            RSA rsaProvider = CreateRSACryptoProvider(masterKeyPath, isSystemOp: true);
            using EncryptedColumnEncryptionKeyParameters cekDecryptionParameters = new(rsaProvider, masterKeyPath, MasterKeyType, KeyPathReference);

            return cekDecryptionParameters.Decrypt(encryptedColumnEncryptionKey);
        }

        public override byte[] EncryptColumnEncryptionKey(string? masterKeyPath, string? encryptionAlgorithm, byte[]? columnEncryptionKey)
        {
            if (!OsConstants.IsWindows)
            {
                throw new PlatformNotSupportedException();
            }

            // Validate the input parameters
            ValidateNonEmptyCSPKeyPath(masterKeyPath, isSystemOp: false);

            if (columnEncryptionKey is null)
            {
                throw SQL.NullColumnEncryptionKey();
            }

            if (columnEncryptionKey.Length == 0)
            {
                throw SQL.EmptyColumnEncryptionKey();
            }

            // Validate encryptionAlgorithm
            ValidateEncryptionAlgorithm(encryptionAlgorithm, isSystemOp: false);

            // Create RSA Provider with the given CSP name and key name
            RSA rsaProvider = CreateRSACryptoProvider(masterKeyPath, isSystemOp: false);
            using EncryptedColumnEncryptionKeyParameters cekEncryptionParameters = new(rsaProvider, masterKeyPath, MasterKeyType, KeyPathReference);

            return cekEncryptionParameters.Encrypt(columnEncryptionKey);
        }

        public override byte[] SignColumnMasterKeyMetadata(string? masterKeyPath, bool allowEnclaveComputations)
        {
            throw OsConstants.IsWindows
                ? new NotSupportedException()
                : new PlatformNotSupportedException();
        }

        public override bool VerifyColumnMasterKeyMetadata(string? masterKeyPath, bool allowEnclaveComputations, byte[]? signature)
        {
            throw OsConstants.IsWindows
                ? new NotSupportedException()
                : new PlatformNotSupportedException();
        }
    }
}
