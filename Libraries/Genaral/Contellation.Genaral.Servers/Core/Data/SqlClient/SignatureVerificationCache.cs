using Contellation.Genaral.Enums.Server.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using System.Text;

namespace Core.Data.SqlClient
{
    internal class ColumnMasterKeyMetadataSignatureVerificationCache
    {
        private const int CacheSize = 2000; // Cache size in number of entries.
        private const int CacheTrimThreshold = 300; // Threshold above the cache size when we start trimming.
        private const string _cacheLookupKeySeparator = ":";

        private static readonly TimeSpan s_verificationCacheTimeout = TimeSpan.FromDays(10);

        internal static ColumnMasterKeyMetadataSignatureVerificationCache Instance { get; } = new();

        private readonly MemoryCache _cache;
        private int _inTrim;

        private ColumnMasterKeyMetadataSignatureVerificationCache()
        {
            _cache = new MemoryCache(new MemoryCacheOptions());
        }

        internal SignatureVerificationResult GetSignatureVerificationResult(string keyStoreName, string masterKeyPath, bool allowEnclaveComputations, byte[] signature)
        {
            ValidateStringArgumentNotNullOrEmpty(masterKeyPath, nameof(masterKeyPath), nameof(GetSignatureVerificationResult));
            ValidateStringArgumentNotNullOrEmpty(keyStoreName, nameof(keyStoreName), nameof(GetSignatureVerificationResult));
            ValidateSignatureNotNullOrEmpty(signature, nameof(GetSignatureVerificationResult));

            string cacheLookupKey = GetCacheLookupKey(masterKeyPath, allowEnclaveComputations, signature, keyStoreName);

            if (!_cache.TryGetValue(cacheLookupKey, out bool value))
            {
                return SignatureVerificationResult.NotFound;
            }

            return value ? SignatureVerificationResult.True : SignatureVerificationResult.False;
        }

        internal void AddSignatureVerificationResult(string keyStoreName, string masterKeyPath, bool allowEnclaveComputations, byte[] signature, bool result)
        {
            ValidateStringArgumentNotNullOrEmpty(masterKeyPath, nameof(masterKeyPath), nameof(AddSignatureVerificationResult));
            ValidateStringArgumentNotNullOrEmpty(keyStoreName, nameof(keyStoreName), nameof(AddSignatureVerificationResult));
            ValidateSignatureNotNullOrEmpty(signature, nameof(AddSignatureVerificationResult));

            string cacheLookupKey = GetCacheLookupKey(masterKeyPath, allowEnclaveComputations, signature, keyStoreName);

            TrimCacheIfNeeded();

            _cache.Set(cacheLookupKey, result, absoluteExpirationRelativeToNow: s_verificationCacheTimeout);
        }

        private static void ValidateSignatureNotNullOrEmpty(byte[] signature, string methodName)
        {
            if (signature is null)
            {
                throw SQL.NullArgumentInternal(nameof(signature), nameof(ColumnMasterKeyMetadataSignatureVerificationCache), methodName);
            }
            if (signature.Length == 0)
            {
                throw SQL.EmptyArgumentInternal(nameof(signature), nameof(ColumnMasterKeyMetadataSignatureVerificationCache), methodName);
            }
        }

        private static void ValidateStringArgumentNotNullOrEmpty(string value, string argumentName, string methodName)
        {
            if (value is null)
            {
                throw SQL.NullArgumentInternal(argumentName, nameof(ColumnMasterKeyMetadataSignatureVerificationCache), methodName);
            }
            if (string.IsNullOrWhiteSpace(value))
            {
                throw SQL.EmptyArgumentInternal(argumentName, nameof(ColumnMasterKeyMetadataSignatureVerificationCache), methodName);
            }
        }


        private void TrimCacheIfNeeded()
        {
            long currentCacheSize = _cache.Count;
            if (currentCacheSize <= CacheSize + CacheTrimThreshold || Interlocked.CompareExchange(ref _inTrim, 1, 0) != 0)
            {
                return;
            }

            try
            {
                _cache.Compact((double)(currentCacheSize - CacheSize) / currentCacheSize * 100);
            }
            finally
            {
                Interlocked.Exchange(ref _inTrim, 0);
            }
        }

        private static string GetCacheLookupKey(string masterKeyPath, bool allowEnclaveComputations, byte[] signature, string keyStoreName)
        {
            int cacheCapacity =
                keyStoreName.Length +
                masterKeyPath.Length +
                SqlSecurityUtility.GetBase64LengthFromByteLength(signature.Length) +
                4 * _cacheLookupKeySeparator.Length +
                10 /* boolean value + buffer */;

            return new StringBuilder(keyStoreName, capacity: cacheCapacity)
                .Append(_cacheLookupKeySeparator)
                .Append(masterKeyPath)
                .Append(_cacheLookupKeySeparator)
                .Append(allowEnclaveComputations)
                .Append(_cacheLookupKeySeparator)
                .Append(Convert.ToBase64String(signature))
                .Append(_cacheLookupKeySeparator)
                .ToString();
        }
    }
}
