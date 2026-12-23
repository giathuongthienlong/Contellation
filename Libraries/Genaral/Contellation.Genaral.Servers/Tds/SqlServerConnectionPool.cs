// Thêm mới: Bộ quản lý nhóm kết nối (Connection Pool) gọn nhẹ, an toàn đa luồng cho trình điều khiển TDS thuần .NET.
// Giúp tái sử dụng phiên TCP+TLS mà không phải bắt tay lại mỗi truy vấn, đồng thời giới hạn MaxPoolSize và loại bỏ kết nối hỏng/rảnh quá lâu.
using System.Collections.Concurrent;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Tay cầm mượn kết nối từ <see cref="SqlServerConnectionPool"/>; khi <see cref="Dispose"/> sẽ tự trả kết nối về pool (hoặc đóng nếu hỏng).
    /// </summary>
    internal sealed class PooledConnectionLease : IAsyncDisposable, IDisposable
    {
        private readonly PoolBucket? _bucket;
        private bool _released;

        public SqlServerConnection Connection { get; }

        public PooledConnectionLease(SqlServerConnection connection, PoolBucket? bucket)
        {
            Connection = connection;
            _bucket = bucket;
        }

        public void Dispose()
        {
            if (_released) return;
            _released = true;

            if (_bucket is not null)
                _bucket.Return(Connection);
            else
                Connection.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// Một ngăn pool riêng biệt cho từng cấu hình kết nối (máy chủ + DB + tài khoản + tùy chọn TLS).
    /// </summary>
    internal sealed class PoolBucket : IDisposable
    {
        private readonly SqlServerOptions _options;
        private readonly ConcurrentBag<SqlServerConnection> _idle = new();
        private readonly SemaphoreSlim _slots;

        public PoolBucket(SqlServerOptions options)
        {
            _options = options;
            _slots = new SemaphoreSlim(options.MaxPoolSize, options.MaxPoolSize);
        }

        public async Task<PooledConnectionLease> RentAsync(CancellationToken ct)
        {
            using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            waitCts.CancelAfter(TimeSpan.FromSeconds(_options.ConnectTimeoutSeconds));

            await _slots.WaitAsync(waitCts.Token).ConfigureAwait(false);
            try
            {
                TimeSpan maxIdle = TimeSpan.FromSeconds(_options.IdleTimeoutSeconds);
                while (_idle.TryTake(out SqlServerConnection? candidate))
                {
                    if (candidate.IsOpen && !candidate.HasActiveTransaction && (DateTime.UtcNow - candidate.LastUsedUtc) < maxIdle)
                    {
                        candidate.MarkForReset();
                        return new PooledConnectionLease(candidate, this);
                    }

                    candidate.Dispose();
                }

                var fresh = new SqlServerConnection(_options);
                await fresh.OpenAsync(ct).ConfigureAwait(false);
                return new PooledConnectionLease(fresh, this);
            }
            catch
            {
                _slots.Release();
                throw;
            }
        }

        public void Return(SqlServerConnection connection)
        {
            try
            {
                if (connection.IsOpen && !connection.HasActiveTransaction)
                    _idle.Add(connection);
                else
                    connection.Dispose();
            }
            finally
            {
                _slots.Release();
            }
        }

        public void Clear()
        {
            while (_idle.TryTake(out SqlServerConnection? conn))
                conn.Dispose();
        }

        public void Dispose()
        {
            Clear();
            _slots.Dispose();
        }
    }

    /// <summary>
    /// Quản lý tập trung các nhóm kết nối SQL Server theo chuỗi kết nối.
    /// </summary>
    public static class SqlServerConnectionPool
    {
        private static readonly ConcurrentDictionary<string, PoolBucket> _pools = new();

        /// <summary>
        /// Mượn một kết nối đã mở sẵn từ pool (hoặc mở mới nếu pool tắt / chưa có kết nối rảnh).
        /// </summary>
        internal static async Task<PooledConnectionLease> RentAsync(SqlServerOptions options, CancellationToken ct)
        {
            if (!options.Pooling)
            {
                var conn = new SqlServerConnection(options);
                await conn.OpenAsync(ct).ConfigureAwait(false);
                return new PooledConnectionLease(conn, bucket: null);
            }

            string key = options.BuildPoolKey();
            PoolBucket bucket = _pools.GetOrAdd(key, _ => new PoolBucket(options));
            return await bucket.RentAsync(ct).ConfigureAwait(false);
        }

        /// <summary>Đóng và xóa toàn bộ kết nối rảnh thuộc một chuỗi kết nối cụ thể.</summary>
        public static void ClearPool(string connectionString)
        {
            string key = SqlServerOptions.Parse(connectionString).BuildPoolKey();
            if (_pools.TryGetValue(key, out PoolBucket? bucket))
                bucket.Clear();
        }

        /// <summary>Đóng và xóa toàn bộ kết nối rảnh trong tất cả các pool.</summary>
        public static void ClearAllPools()
        {
            foreach (PoolBucket bucket in _pools.Values)
                bucket.Clear();
        }
    }
}
