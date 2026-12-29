// Thêm mới: Bộ nhớ đệm trong RAM thuần .NET BCL (ConcurrentDictionary) có TTL, giới hạn dung lượng và hủy theo tiền tố công ty.
using BLL.Interfaces.Caching;
using System.Collections.Concurrent;

namespace BLL.Heplers.Caching
{
    public sealed class InMemoryCacheService : In_CacheService
    {
        private sealed record CacheEntry(object? Value, DateTime ExpiresAtUtc);

        private readonly ConcurrentDictionary<string, CacheEntry> _store = new(StringComparer.Ordinal);
        private readonly int _maxEntries;
        private readonly TimeSpan _defaultTtl;

        public InMemoryCacheService(int maxEntries = 2000, TimeSpan? defaultTtl = null)
        {
            _maxEntries = Math.Max(100, maxEntries);
            _defaultTtl = defaultTtl ?? TimeSpan.FromMinutes(3);
        }

        public string BuildTenantKey(IReadOnlyCollection<string> companyIds, string scope, string suffix)
        {
            string tenantPart = companyIds is null || companyIds.Count == 0
                ? "none"
                : string.Join(",", companyIds.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
            return $"t:{tenantPart}|s:{scope}|k:{suffix}";
        }

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null)
        {
            DateTime now = DateTime.UtcNow;
            if (_store.TryGetValue(key, out CacheEntry? existing) && existing.ExpiresAtUtc > now)
                return (T)existing.Value!;

            T value = await factory().ConfigureAwait(false);
            if (_store.Count >= _maxEntries)
                EvictExpiredOrOldest(now);

            DateTime expires = now.Add(ttl ?? _defaultTtl);
            _store[key] = new CacheEntry(value, expires);
            return value;
        }

        public void Remove(string key) => _store.TryRemove(key, out _);

        public void RemoveByPrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return;
            foreach (string key in _store.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal) || key.Contains($"|s:{prefix}|", StringComparison.Ordinal))
                    _store.TryRemove(key, out _);
            }
        }

        private void EvictExpiredOrOldest(DateTime now)
        {
            int removed = 0;
            foreach (var kv in _store)
            {
                if (kv.Value.ExpiresAtUtc <= now && _store.TryRemove(kv.Key, out _))
                    removed++;
            }
            if (removed == 0)
            {
                foreach (var kv in _store.OrderBy(x => x.Value.ExpiresAtUtc).Take(_maxEntries / 10))
                    _store.TryRemove(kv.Key, out _);
            }
        }
    }
}
