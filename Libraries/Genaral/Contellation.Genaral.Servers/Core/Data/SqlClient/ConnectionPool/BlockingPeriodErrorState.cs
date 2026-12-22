#nullable enable

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class BlockingPeriodErrorState : IDisposable
    {
        private static readonly TimeSpan InitialWait = TimeSpan.FromSeconds(5);

        private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(60);

        private readonly int _ownerPoolId;

        private readonly ManualResetEvent? _errorEvent;

        private readonly TimeProvider _timeProvider;

        private readonly object _lock = new();

        private volatile Exception? _cachedException;

        private volatile bool _inElevatedState;

        private ITimer? _exitTimer;

        private TimeSpan _nextWait = InitialWait;

        internal BlockingPeriodErrorState(int ownerPoolId, ManualResetEvent? errorEvent = null, TimeProvider? timeProvider = null)
        {
            _ownerPoolId = ownerPoolId;
            _errorEvent = errorEvent;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        internal bool HasError => _cachedException is not null;

        internal void ThrowIfActive()
        {
            Exception? cached = _cachedException;
            if (cached is null)
            {
                return;
            }

            throw cached is SqlException sqlEx ? sqlEx.InternalClone() : cached;
        }

        internal void Enter(Exception ex)
        {
            TimeSpan wait;
            ITimer? oldTimer;

            lock (_lock)
            {
                _inElevatedState = true;
                _cachedException = ex;
                wait = _nextWait;

                ITimer newTimer = ADP.UnsafeCreateTimer(
                    _timeProvider,
                    ExitCallback,
                    this,
                    wait,
                    wait);
                oldTimer = _exitTimer;
                _exitTimer = newTimer;

                // Bump the backoff for the next failure, capped at MaxWait. FR-008.
                TimeSpan doubled = _nextWait + _nextWait;
                _nextWait = doubled > MaxWait ? MaxWait : doubled;

                try
                {
                    _errorEvent?.Set();
                }
                catch
                {
                }
            }

            oldTimer?.Dispose();

            SqlClientEventSource.Log.TryPoolerTraceEvent(
                "<prov.DbConnectionPool.EnterErrorState|RES|CPOOL> {0}, Entering blocking period for {1}ms.",
                _ownerPoolId,
                (int)wait.TotalMilliseconds);
        }

        internal void Clear()
        {
            if (!_inElevatedState)
            {
                return;
            }

            ITimer? oldTimer;

            lock (_lock)
            {
                _cachedException = null;
                _nextWait = InitialWait;
                _inElevatedState = false;
                oldTimer = _exitTimer;
                _exitTimer = null;

                try
                {
                    _errorEvent?.Reset();
                }
                catch
                {
                }
            }

            oldTimer?.Dispose();

            SqlClientEventSource.Log.TryPoolerTraceEvent(
                "<prov.DbConnectionPool.ClearErrorState|RES|CPOOL> {0}, Error state cleared.", _ownerPoolId);
        }

        private static void ExitCallback(BlockingPeriodErrorState state)
        {
            ITimer? oldTimer;

            lock (state._lock)
            {
                state._cachedException = null;
                oldTimer = state._exitTimer;
                state._exitTimer = null;

                try
                {
                    state._errorEvent?.Reset();
                }
                catch
                {
                }
            }

            oldTimer?.Dispose();

            SqlClientEventSource.Log.TryPoolerTraceEvent(
                "<prov.DbConnectionPool.ExitErrorStateCallback|RES|CPOOL> {0}, Exiting blocking period.", state._ownerPoolId);
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _cachedException = null;
                _inElevatedState = false;
                ITimer? timerToDispose = _exitTimer;
                _exitTimer = null;
                timerToDispose?.Dispose();
            }

        }
    }
}
