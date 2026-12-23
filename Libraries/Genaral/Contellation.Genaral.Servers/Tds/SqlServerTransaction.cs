// Thêm mới: Quản lý giao dịch SQL Server (Commit / Rollback / tự động Rollback khi Dispose nếu chưa Commit).
namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Đại diện một giao dịch đang hoạt động trên <see cref="SqlServerConnection"/>.
    /// Nếu bị <see cref="DisposeAsync"/> mà chưa gọi <see cref="CommitAsync"/>, giao dịch sẽ tự động Rollback an toàn.
    /// </summary>
    public sealed class SqlServerTransaction : IAsyncDisposable, IDisposable
    {
        private readonly SqlServerConnection _connection;
        private bool _completed;

        internal SqlServerTransaction(SqlServerConnection connection)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        }

        /// <summary>Xác nhận (Commit) toàn bộ thay đổi trong giao dịch.</summary>
        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_completed)
                throw new InvalidOperationException("Giao dịch đã được Commit hoặc Rollback trước đó.");

            await _connection.ExecuteBatchAsync("COMMIT TRANSACTION;", ct).ConfigureAwait(false);
            _completed = true;
        }

        /// <summary>Hoàn tác (Rollback) toàn bộ thay đổi trong giao dịch.</summary>
        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_completed)
                return;

            try
            {
                if (_connection.IsOpen && _connection.HasActiveTransaction)
                    await _connection.ExecuteBatchAsync("IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;", ct).ConfigureAwait(false);
            }
            finally
            {
                _completed = true;
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (!_completed)
            {
                try { await RollbackAsync().ConfigureAwait(false); } catch { }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (!_completed)
            {
                try { RollbackAsync().GetAwaiter().GetResult(); } catch { }
            }
        }
    }
}
