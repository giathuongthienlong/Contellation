using Core.Data.Common;
using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class PoolReclaimer : IDisposable
    {
        internal static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(1);

        private readonly ChannelDbConnectionPool _pool;

        private readonly ITimer _timer;

        private readonly object _lock = new();

        private int _parkedWaiters;

        private bool _armed;

        private bool _disposed;

        internal PoolReclaimer(ChannelDbConnectionPool pool, TimeProvider timeProvider)
        {
            _pool = pool;

            _timer = ADP.UnsafeCreateTimer(
                timeProvider,
                static reclaimer => reclaimer.OnSweepCallback(),
                this,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan);
        }

        #region Internal test surface

        internal bool IsTimerEnabled
        {
            get
            {
                lock (_lock)
                {
                    return _armed;
                }
            }
        }

        internal int ParkedWaiters
        {
            get
            {
                lock (_lock)
                {
                    return _parkedWaiters;
                }
            }
        }

        #endregion

        internal void EnterParkedWait()
        {
            lock (_lock)
            {
                _parkedWaiters++;

                if (_armed || _disposed)
                {
                    return;
                }

                _armed = true;
                _timer.Change(SweepInterval, Timeout.InfiniteTimeSpan);

                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "PoolReclaimer.EnterParkedWait | INFO | {0}, Sweep timer started.", _pool.Id);
            }
        }

        internal void ExitParkedWait()
        {
            lock (_lock)
            {
                Debug.Assert(_parkedWaiters > 0, "ExitParkedWait called without a matching EnterParkedWait.");

                if (_parkedWaiters > 0)
                {
                    _parkedWaiters--;
                }

                if (_parkedWaiters != 0 || !_armed)
                {
                    return;
                }

                _armed = false;
                _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "PoolReclaimer.ExitParkedWait | INFO | {0}, Sweep timer stopped, no parked waiters.", _pool.Id);
            }
        }

        internal void OnSweepCallback()
        {
            lock (_lock)
            {
                if (!_armed || _disposed)
                {
                    return;
                }
            }

            try
            {
                if (_pool.IsRunning)
                {
                    _pool.ReclaimEmancipatedConnections();
                }
            }
            catch (Exception ex)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "PoolReclaimer.OnSweepCallback | ERR | {0}, Sweep threw, continuing: {1}.", _pool.Id, ex);
            }

            lock (_lock)
            {
                if (_armed && !_disposed)
                {
                    _timer.Change(SweepInterval, Timeout.InfiniteTimeSpan);
                }
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _disposed = true;
                _armed = false;
                _timer.Dispose();
            }
        }
    }
}
