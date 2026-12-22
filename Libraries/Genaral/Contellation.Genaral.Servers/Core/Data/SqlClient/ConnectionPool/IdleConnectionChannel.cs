using Contellation.General.Interfaces.Server;
using Core.Data.ProviderBase;
using System.Threading.Channels;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class IdleConnectionChannel
    {
        private readonly ChannelReader<DbConnectionInternal?> _reader;
        private readonly ChannelWriter<DbConnectionInternal?> _writer;
        private readonly In_SqlClientMetrics _metrics;
        private volatile int _count;

        internal IdleConnectionChannel(In_SqlClientMetrics? metrics = null)
        {
            var channel = Channel.CreateUnbounded<DbConnectionInternal?>();
            _reader = channel.Reader;
            _writer = channel.Writer;
            _metrics = metrics ?? SqlClientDiagnostics.Metrics;
        }

        internal bool Complete() => _writer.TryComplete();

        internal int Count => _count;

        internal bool TryWrite(DbConnectionInternal? connection)
        {
            if (_writer.TryWrite(connection))
            {
                if (connection is not null)
                {
                    Interlocked.Increment(ref _count);
                    _metrics.EnterFreeConnection();
                }
                return true;
            }

            return false;
        }

        internal bool TryRead(out DbConnectionInternal? connection)
        {
            if (_reader.TryRead(out connection))
            {
                if (connection is not null)
                {
                    Interlocked.Decrement(ref _count);
                    _metrics.ExitFreeConnection();
                }

                return true;
            }

            return false;
        }

        internal async ValueTask<DbConnectionInternal?> ReadAsync(CancellationToken cancellationToken)
        {
            var connection = await _reader.ReadAsync(cancellationToken).ConfigureAwait(false);

            if (connection is not null)
            {
                Interlocked.Decrement(ref _count);
                _metrics.ExitFreeConnection();
            }

            return connection;
        }
    }
}
