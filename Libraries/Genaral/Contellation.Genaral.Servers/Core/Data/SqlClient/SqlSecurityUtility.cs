using Contellation.Genaral.Enums.Server.SqlClient;
using Contellation.Genaral.Heplers.Server;
using Core.Data.Common;
using Core.Data.SqlClient.AlwaysEncrypted;
using Core.Data.SqlClient.Parser;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Core.Data.SqlClient
{
    internal static class SqlSecurityUtility
    {
#nullable enable

#if NET
        public static void GetHMACWithSHA256(ReadOnlySpan<byte> plainText, ReadOnlySpan<byte> key, Span<byte> hash)
        {
            Debug.Assert(hash.Length != 0 && hash.Length <= HMACSHA256.HashSizeInBytes);

            // We can't guarantee that the destination buffer will be large enough to hold the entire hash.
            // If it is large enough though, we can write directly into it to avoid an extra copy. In both
            // circumstances, we've guaranteed that the destination buffer is large enough to hold the hash.
            if (hash.Length == HMACSHA256.HashSizeInBytes)
            {
                _ = HMACSHA256.TryHashData(key, plainText, hash, out _);
            }
            else
            {
                Span<byte> hashBuffer = stackalloc byte[HMACSHA256.HashSizeInBytes];

                _ = HMACSHA256.TryHashData(key, plainText, hashBuffer, out _);
                hashBuffer.Slice(0, hash.Length).CopyTo(hash);
            }
        }
#else
        public static void GetHMACWithSHA256(byte[] plainText, byte[] key, byte[] hash)
        {
            const int MaxSHA256HashBytes = 32;

            Debug.Assert(key != null && plainText != null);
            Debug.Assert(hash.Length != 0 && hash.Length <= MaxSHA256HashBytes);

            using HMACSHA256 hmac = new(key);
            byte[] computedHash = hmac.ComputeHash(plainText);

            // Truncate the hash if needed
            Buffer.BlockCopy(computedHash, 0, hash, 0, hash.Length);
        }
#endif

#nullable restore

        /// <summary>
        /// Generates cryptographically random bytes
        /// </summary>
        /// <param name="randomBytes">No of cryptographically random bytes to be generated</param>
        /// <returns>A byte array containing cryptographically generated random bytes</returns>
        internal static void GenerateRandomBytes(byte[] randomBytes)
        {
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
        }

        /// <summary>
        /// Compares two byte arrays and returns true if all bytes are equal
        /// </summary>
        /// <param name="buffer1">input buffer</param>
        /// <param name="buffer2">another buffer to be compared against</param>
        /// <param name="buffer2Index"></param>
        /// <param name="lengthToCompare"></param>
        /// <returns>returns true if both the arrays have the same byte values else returns false</returns>
        internal static bool CompareBytes(byte[] buffer1, byte[] buffer2, int buffer2Index, int lengthToCompare)
        {
            if (buffer1 == null || buffer2 == null)
            {
                return false;
            }

            Debug.Assert(buffer2Index > -1 && buffer2Index < buffer2.Length, "invalid index");// bounds on buffer2Index
            if ((buffer2.Length - buffer2Index) < lengthToCompare)
            {
                return false;
            }

            for (int index = 0; index < buffer1.Length && index < lengthToCompare; ++index)
            {
                if (buffer1[index] != buffer2[buffer2Index + index])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Return the algorithm name mapped to an Id.
        /// </summary>
        /// <param name="cipherAlgorithmId"></param>
        /// <param name="cipherAlgorithmName"></param>
        /// <returns></returns>
        private static string ValidateAndGetEncryptionAlgorithmName(byte cipherAlgorithmId, string cipherAlgorithmName)
        {
            if (TdsEnums.CustomCipherAlgorithmId == cipherAlgorithmId)
            {
                if (cipherAlgorithmName == null)
                {
                    throw SQL.NullColumnEncryptionAlgorithm(EncryptionAlgorithmFactoryList.RegisteredCipherAlgorithmNames);
                }

                return cipherAlgorithmName;
            }
            else if (TdsEnums.AEAD_AES_256_CBC_HMAC_SHA256 == cipherAlgorithmId)
            {
                return SqlAeadAes256CbcHmac256Algorithm.AlgorithmName;
            }
            else
            {
                throw SQL.UnknownColumnEncryptionAlgorithmId(cipherAlgorithmId, GetRegisteredCipherAlgorithmIds());
            }
        }

        /// <summary>
        /// Retrieves a string with comma separated list of registered algorithm Ids (enclosed in quotes).
        /// </summary>
        private static string GetRegisteredCipherAlgorithmIds()
        {
            return @"'1', '2'";
        }

        /// <summary>
        /// Encrypts the plaintext.
        /// </summary>
        internal static byte[] EncryptWithKey(byte[] plainText, SqlCipherMetadata md, SqlConnection connection, SqlCommand command)
        {
            // Initialize cipherAlgo if not already done.
            if (!md.IsAlgorithmInitialized())
            {
                DecryptSymmetricKey(md, connection, command, isAsync: false, CancellationToken.None)
                    .GetAwaiter().GetResult();
            }

            Debug.Assert(md.IsAlgorithmInitialized(), "Encryption Algorithm is not initialized");
            byte[] cipherText = md.CipherAlgorithm.EncryptData(plainText); // this call succeeds or throws.
            if (cipherText == null || 0 == cipherText.Length)
            {
                throw SQL.NullCipherText();
            }

            return cipherText;
        }

        /// <summary>
        /// Gets a string with first/last 10 bytes in the buff (useful for exception handling).
        /// </summary>
        internal static string GetBytesAsString(byte[] buff, bool fLast, int countOfBytes)
        {
            int count = (buff.Length > countOfBytes) ? countOfBytes : buff.Length;
            int startIndex = 0;
            if (fLast)
            {
                startIndex = buff.Length - count;
                Debug.Assert(startIndex >= 0);
            }

            return BitConverter.ToString(buff, startIndex, count);
        }

        /// <summary>
        /// Decrypts the ciphertext.
        /// </summary>
        internal static byte[] DecryptWithKey(byte[] cipherText, SqlCipherMetadata md, SqlConnection connection, SqlCommand command)
        {
            // Initialize cipherAlgo if not already done.
            if (!md.IsAlgorithmInitialized())
            {
                DecryptSymmetricKey(md, connection, command, isAsync: false, CancellationToken.None)
                    .GetAwaiter().GetResult();
            }

            Debug.Assert(md.IsAlgorithmInitialized(), "Decryption Algorithm is not initialized");
            try
            {
                byte[] plainText = md.CipherAlgorithm.DecryptData(cipherText); // this call succeeds or throws.
                if (plainText == null)
                {
                    throw SQL.NullPlainText();
                }

                return plainText;
            }
            catch (Exception e)
            {
                // compute the strings to pass
                string keyStr = GetBytesAsString(md.EncryptionKeyInfo.encryptedKey, fLast: true, countOfBytes: 10);
                string valStr = GetBytesAsString(cipherText, fLast: false, countOfBytes: 10);
                throw SQL.ThrowDecryptionFailed(keyStr, valStr, e);
            }
        }

        internal static async ValueTask DecryptSymmetricKey(
            SqlCipherMetadata md,
            SqlConnection connection,
            SqlCommand command,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            Debug.Assert(md is not null, "md should not be null in DecryptSymmetricKey.");

            (SymmetricKey symKey, SqlEncryptionKeyInfo encryptionkeyInfoChosen) =
                await DecryptSymmetricKey(
                    md.EncryptionInfo, connection, command, isAsync, cancellationToken)
                    .ConfigureAwait(false);

            // Given the symmetric key instantiate a SqlClientEncryptionAlgorithm object and cache it in metadata
            md.CipherAlgorithm = null;
            SqlClientEncryptionAlgorithm cipherAlgorithm = null;
            string algorithmName = ValidateAndGetEncryptionAlgorithmName(md.CipherAlgorithmId, md.CipherAlgorithmName); // may throw
            EncryptionAlgorithmFactoryList.GetAlgorithm(symKey, md.EncryptionType, algorithmName, out cipherAlgorithm); // will validate algorithm name and type
            Debug.Assert(cipherAlgorithm is not null);
            md.CipherAlgorithm = cipherAlgorithm;
            md.EncryptionKeyInfo = encryptionkeyInfoChosen;
        }

        internal static async ValueTask<(SymmetricKey Key, SqlEncryptionKeyInfo KeyInfoChosen)> DecryptSymmetricKey(
            SqlTceCipherInfoEntry sqlTceCipherInfoEntry,
            SqlConnection connection,
            SqlCommand command,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            Debug.Assert(connection is not null, "Connection should not be null.");
            Debug.Assert(sqlTceCipherInfoEntry is not null, "sqlTceCipherInfoEntry should not be null in DecryptSymmetricKey.");
            Debug.Assert(sqlTceCipherInfoEntry.ColumnEncryptionKeyValues is not null,
                    "sqlTceCipherInfoEntry.ColumnEncryptionKeyValues should not be null in DecryptSymmetricKey.");

            SymmetricKey sqlClientSymmetricKey = null;
            SqlEncryptionKeyInfo encryptionkeyInfoChosen = null;
            Exception lastException = null;
            SymmetricKeyCache globalCekCache = SymmetricKeyCache.Instance;

            foreach (SqlEncryptionKeyInfo keyInfo in sqlTceCipherInfoEntry.ColumnEncryptionKeyValues)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    sqlClientSymmetricKey = ShouldUseInstanceLevelProviderFlow(keyInfo.keyStoreName, connection, command) ?
                        await GetKeyFromLocalProviders(
                            keyInfo, connection, command, isAsync, cancellationToken)
                            .ConfigureAwait(false) :
                        await globalCekCache.GetKey(
                            keyInfo, connection, command, isAsync, cancellationToken)
                            .ConfigureAwait(false);
                    encryptionkeyInfoChosen = keyInfo;
                    break;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // The caller cancelled. Do not treat this as a failure of this particular key and do not
                    // attempt the remaining keys; propagate cancellation to the caller.
                    throw;
                }
                catch (Exception e)
                {
                    lastException = e;
                }
            }

            if (sqlClientSymmetricKey is null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Debug.Assert(lastException is not null, "CEK decryption failed without raising exceptions");
                throw lastException;
            }

            Debug.Assert(encryptionkeyInfoChosen is not null, "encryptionkeyInfoChosen must have a value.");

            return (sqlClientSymmetricKey, encryptionkeyInfoChosen);
        }

        private static async ValueTask<SymmetricKey> GetKeyFromLocalProviders(
            SqlEncryptionKeyInfo keyInfo,
            SqlConnection connection,
            SqlCommand command,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string serverName = connection.DataSource;
            Debug.Assert(serverName is not null, @"serverName should not be null.");

            Debug.Assert(SqlConnection.ColumnEncryptionTrustedMasterKeyPaths is not null, @"SqlConnection.ColumnEncryptionTrustedMasterKeyPaths should not be null");

            ThrowIfKeyPathIsNotTrustedForServer(serverName, keyInfo.keyPath);
            if (!TryGetColumnEncryptionKeyStoreProvider(keyInfo.keyStoreName, out SqlColumnEncryptionKeyStoreProvider provider, connection, command))
            {
                throw SQL.UnrecognizedKeyStoreProviderName(keyInfo.keyStoreName,
                    SqlConnection.GetColumnEncryptionSystemKeyStoreProvidersNames(),
                    GetListOfProviderNamesThatWereSearched(connection, command));
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Wrap provider failures, but preserve cancellation requested by the caller.
            byte[] plaintextKey;
            try
            {
                plaintextKey = isAsync
                    ? await provider.DecryptColumnEncryptionKeyAsync(
                        keyInfo.keyPath, keyInfo.algorithmName, keyInfo.encryptedKey,
                        cancellationToken).ConfigureAwait(false)
                    : provider.DecryptColumnEncryptionKey(
                        keyInfo.keyPath, keyInfo.algorithmName, keyInfo.encryptedKey);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                // Generate a new exception and throw.
                string keyHex = GetBytesAsString(keyInfo.encryptedKey, fLast: true, countOfBytes: 10);
                throw SQL.KeyDecryptionFailed(keyInfo.keyStoreName, keyHex, e);
            }

            return new SymmetricKey(plaintextKey);
        }

        internal static int GetBase64LengthFromByteLength(int byteLength)
        {
            Debug.Assert(byteLength <= UInt16.MaxValue, @"Encrypted column encryption key cannot be larger than 65536 bytes");

            // Base64 encoding uses 1 character to encode 6 bits which means 4 characters for 3 bytes and pads to 4 byte multiples.
            return (int)((double)byteLength * 4 / 3) + 4;
        }

        internal static async ValueTask VerifyColumnMasterKeySignature(
            string keyStoreName,
            string keyPath,
            bool isEnclaveEnabled,
            byte[] CMKSignature,
            SqlConnection connection,
            SqlCommand command,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool isValidSignature = false;

            try
            {
                Debug.Assert(SqlConnection.ColumnEncryptionTrustedMasterKeyPaths is not null,
                        @"SqlConnection.ColumnEncryptionTrustedMasterKeyPaths should not be null");

                if (CMKSignature is null || CMKSignature.Length == 0)
                {
                    throw SQL.ColumnMasterKeySignatureNotFound(keyPath);
                }

                ThrowIfKeyPathIsNotTrustedForServer(connection.DataSource, keyPath);

                // Attempt to look up the provider and verify CMK Signature
                if (!TryGetColumnEncryptionKeyStoreProvider(keyStoreName, out SqlColumnEncryptionKeyStoreProvider provider, connection, command))
                {
                    throw SQL.InvalidKeyStoreProviderName(keyStoreName,
                        SqlConnection.GetColumnEncryptionSystemKeyStoreProvidersNames(),
                        GetListOfProviderNamesThatWereSearched(connection, command));
                }

                if (ShouldUseInstanceLevelProviderFlow(keyStoreName, connection, command))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    isValidSignature = isAsync
                        ? await provider.VerifyColumnMasterKeyMetadataAsync(
                            keyPath, isEnclaveEnabled, CMKSignature, cancellationToken)
                            .ConfigureAwait(false)
                        : provider.VerifyColumnMasterKeyMetadata(
                            keyPath, isEnclaveEnabled, CMKSignature);
                }
                else
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    SignatureVerificationResult cachedResult = ColumnMasterKeyMetadataSignatureVerificationCache.Instance
                        .GetSignatureVerificationResult(keyStoreName, keyPath, isEnclaveEnabled, CMKSignature);

                    if (cachedResult == SignatureVerificationResult.NotFound)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        isValidSignature = isAsync
                            ? await provider.VerifyColumnMasterKeyMetadataAsync(
                                keyPath, isEnclaveEnabled, CMKSignature, cancellationToken)
                                .ConfigureAwait(false)
                            : provider.VerifyColumnMasterKeyMetadata(
                                keyPath, isEnclaveEnabled, CMKSignature);
                        cancellationToken.ThrowIfCancellationRequested();
                        ColumnMasterKeyMetadataSignatureVerificationCache.Instance
                            .AddSignatureVerificationResult(keyStoreName, keyPath, isEnclaveEnabled, CMKSignature, isValidSignature);
                    }
                    else
                    {
                        isValidSignature = cachedResult == SignatureVerificationResult.True;
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw SQL.UnableToVerifyColumnMasterKeySignature(e);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!isValidSignature)
            {
                throw SQL.ColumnMasterKeySignatureVerificationFailed(keyPath);
            }
        }

        // Instance-level providers will be used if at least one is registered on a connection or command and
        // the required provider is not a system provider. System providers are pre-registered globally and
        // must use the global provider flow
        private static bool ShouldUseInstanceLevelProviderFlow(string keyStoreName, SqlConnection connection, SqlCommand command)
        {
            return InstanceLevelProvidersAreRegistered(connection, command) &&
                !keyStoreName.StartsWith(ADP.ColumnEncryptionSystemProviderNamePrefix, StringComparison.Ordinal);
        }

        private static bool InstanceLevelProvidersAreRegistered(SqlConnection connection, SqlCommand command) =>
            connection.HasColumnEncryptionKeyStoreProvidersRegistered ||
            (command is not null && command.HasColumnEncryptionKeyStoreProvidersRegistered);

        internal static void ThrowIfKeyPathIsNotTrustedForServer(string serverName, string keyPath)
        {
            // Check against the trusted key paths
            // Get the List corresponding to the connected server
            if (SqlConnection.ColumnEncryptionTrustedMasterKeyPaths.TryGetValue(serverName, out IList<string> trustedKeyPaths))
            {
                // If the list is null or is empty or if the keyPath doesn't exist in the trusted key paths, then throw an exception.

                bool pathIsKnown = false;
                if (trustedKeyPaths != null)
                {
                    foreach (string candidate in trustedKeyPaths)
                    {
                        if (string.Equals(keyPath, candidate, StringComparison.InvariantCultureIgnoreCase))
                        {
                            pathIsKnown = true;
                            break;
                        }
                    }
                }

                if (!pathIsKnown)
                {
                    // throw an exception since the key path is not in the trusted key paths list for this server
                    throw SQL.UntrustedKeyPath(keyPath, serverName);
                }
            }
        }

        internal static bool TryGetColumnEncryptionKeyStoreProvider(string keyStoreName, out SqlColumnEncryptionKeyStoreProvider provider, SqlConnection connection, SqlCommand command)
        {
            Debug.Assert(!string.IsNullOrWhiteSpace(keyStoreName), "Provider name is invalid");

            if (SqlConnection.TryGetSystemColumnEncryptionKeyStoreProvider(keyStoreName, out provider))
            {
                return true;
            }

            // command may be null because some callers do not have a command object, eg SqlBulkCopy
            if (command is not null && command.HasColumnEncryptionKeyStoreProvidersRegistered)
            {
                return command.TryGetColumnEncryptionKeyStoreProvider(keyStoreName, out provider);
            }

            return connection.TryGetColumnEncryptionKeyStoreProvider(keyStoreName, out provider);
        }

        internal static List<string> GetListOfProviderNamesThatWereSearched(SqlConnection connection, SqlCommand command)
        {
            if (command is not null && command.HasColumnEncryptionKeyStoreProvidersRegistered)
            {
                return command.GetColumnEncryptionCustomKeyStoreProvidersNames();
            }

            return connection.GetColumnEncryptionCustomKeyStoreProvidersNames();
        }
    }
}
