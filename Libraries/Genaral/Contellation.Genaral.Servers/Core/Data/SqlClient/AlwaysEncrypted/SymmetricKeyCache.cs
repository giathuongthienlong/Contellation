using Contellation.Genaral.Heplers.Server;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;

#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal sealed class SymmetricKeyCache
    {
        private static readonly SymmetricKeyCache s_singletonInstance = new();

        private readonly MemoryCache _cache;

        private readonly Dictionary<string, KeyLoadGate> _keyLoadGates = new();

        private sealed class KeyLoadGate
        {
            internal readonly SemaphoreSlim Semaphore = new(1, 1);
            internal int Users;
        }

        private SymmetricKeyCache()
        {
            _cache = new MemoryCache(new MemoryCacheOptions());
        }

        public static SymmetricKeyCache Instance => s_singletonInstance;

        internal async ValueTask<SymmetricKey> GetKey(
            SqlEncryptionKeyInfo keyInfo,
            SqlConnection connection,
            SqlCommand? command,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Debug.Assert(connection.DataSource is not null, @"serverName should not be null.");
            string serverName = connection.DataSource!;
            string cacheLookupKey = CreateCacheLookupKey(keyInfo, serverName);

            if (TryGetCachedKey(cacheLookupKey, out SymmetricKey? cachedKey))
            {
                return cachedKey;
            }

            TimeSpan cacheTtl = SqlConnection.ColumnEncryptionKeyCacheTtl;
            if (cacheTtl == TimeSpan.Zero)
            {
                return await LoadKey(
                    keyInfo, connection, command, serverName, cacheLookupKey, cacheTtl,
                    isAsync, cancellationToken)
                    .ConfigureAwait(false);
            }

            KeyLoadGate gate = AddGateUser(cacheLookupKey);
            bool acquired = false;
            try
            {
                if (isAsync)
                {
                    await gate.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    gate.Semaphore.Wait();
                }
                acquired = true;
                return await LoadKey(
                    keyInfo, connection, command, serverName, cacheLookupKey, cacheTtl,
                    isAsync, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                RemoveGateUser(cacheLookupKey, gate, acquired);
            }
        }

        private async ValueTask<SymmetricKey> LoadKey(
            SqlEncryptionKeyInfo keyInfo,
            SqlConnection connection,
            SqlCommand? command,
            string serverName,
            string cacheLookupKey,
            TimeSpan cacheTtl,
            bool isAsync,
            CancellationToken cancellationToken)
        {
            if (TryGetCachedKey(cacheLookupKey, out SymmetricKey? cachedKey))
            {
                return cachedKey;
            }

            SqlColumnEncryptionKeyStoreProvider provider =
                GetTrustedProvider(keyInfo, connection, command, serverName);
            cancellationToken.ThrowIfCancellationRequested();

            byte[] plaintextKey;
            try
            {
                provider.ColumnEncryptionKeyCacheTtl = TimeSpan.Zero;
                plaintextKey = isAsync
                    ? await provider.DecryptColumnEncryptionKeyAsync(
                        keyInfo.keyPath, keyInfo.algorithmName, keyInfo.encryptedKey,
                        cancellationToken)
                        .ConfigureAwait(false)
                    : provider.DecryptColumnEncryptionKey(
                        keyInfo.keyPath, keyInfo.algorithmName, keyInfo.encryptedKey);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                throw KeyDecryptionFailed(keyInfo, e);
            }

            return CacheKey(cacheLookupKey, new SymmetricKey(plaintextKey), cacheTtl);
        }

        private static SqlColumnEncryptionKeyStoreProvider GetTrustedProvider(
            SqlEncryptionKeyInfo keyInfo,
            SqlConnection connection,
            SqlCommand? command,
            string serverName)
        {
            Debug.Assert(SqlConnection.ColumnEncryptionTrustedMasterKeyPaths is not null,
                @"SqlConnection.ColumnEncryptionTrustedMasterKeyPaths should not be null");

            // Verify key path trust before adding the key to the cache.
            SqlSecurityUtility.ThrowIfKeyPathIsNotTrustedForServer(serverName, keyInfo.keyPath);

            if (!SqlSecurityUtility.TryGetColumnEncryptionKeyStoreProvider(
                keyInfo.keyStoreName,
                out SqlColumnEncryptionKeyStoreProvider provider,
                connection,
                command))
            {
                throw SQL.UnrecognizedKeyStoreProviderName(keyInfo.keyStoreName,
                    SqlConnection.GetColumnEncryptionSystemKeyStoreProvidersNames(),
                    SqlSecurityUtility.GetListOfProviderNamesThatWereSearched(connection, command));
            }

            return provider;
        }

        private static Exception KeyDecryptionFailed(SqlEncryptionKeyInfo keyInfo, Exception inner)
        {
            string keyHex = SqlSecurityUtility.GetBytesAsString(
                keyInfo.encryptedKey, fLast: true, countOfBytes: 10);
            return SQL.KeyDecryptionFailed(keyInfo.keyStoreName, keyHex, inner);
        }

        private bool TryGetCachedKey(
            string cacheLookupKey, [NotNullWhen(true)] out SymmetricKey? key)
        {
            return _cache.TryGetValue(cacheLookupKey, out key) && key is not null;
        }

        private SymmetricKey CacheKey(string cacheLookupKey, SymmetricKey key, TimeSpan cacheTtl)
        {
            if (cacheTtl != TimeSpan.Zero)
            {
                _cache.Set(cacheLookupKey, key, absoluteExpirationRelativeToNow: cacheTtl);
            }
            return key;
        }

        private KeyLoadGate AddGateUser(string cacheLookupKey)
        {
            lock (_keyLoadGates)
            {
                if (!_keyLoadGates.TryGetValue(cacheLookupKey, out KeyLoadGate? gate))
                {
                    gate = new KeyLoadGate();
                    _keyLoadGates.Add(cacheLookupKey, gate);
                }
                gate.Users++;
                return gate;
            }
        }

        private void RemoveGateUser(string cacheLookupKey, KeyLoadGate gate, bool acquired)
        {
            if (acquired)
            {
                gate.Semaphore.Release();
            }

            lock (_keyLoadGates)
            {
                if (--gate.Users == 0)
                {
                    _keyLoadGates.Remove(cacheLookupKey);
                    gate.Semaphore.Dispose();
                }
            }
        }

        private static string CreateCacheLookupKey(SqlEncryptionKeyInfo keyInfo, string serverName)
        {
            int capacity = serverName.Length + SqlSecurityUtility.GetBase64LengthFromByteLength(keyInfo.encryptedKey.Length) + keyInfo.keyStoreName.Length + 2 /* separators */;
            StringBuilder cacheLookupKeyBuilder = new(serverName, capacity);
            cacheLookupKeyBuilder.Append(':');
            cacheLookupKeyBuilder.Append(Convert.ToBase64String(keyInfo.encryptedKey));
            cacheLookupKeyBuilder.Append(':');
            cacheLookupKeyBuilder.Append(keyInfo.keyStoreName);

            string cacheLookupKey = cacheLookupKeyBuilder.ToString();
            Debug.Assert(cacheLookupKey.Length <= capacity, "We needed to allocate a larger array");
            return cacheLookupKey;
        }
    }
}
