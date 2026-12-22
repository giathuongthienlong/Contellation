using Contellation.General.Interfaces.Server;
using Core.Data.Common;
using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class PoolPruningGuard
    {
        private const int ClosedFlag = unchecked((int)0x80000000);

        private const int PruningFlag = 0x40000000;

        private const int CountMask = 0x3FFFFFFF;

        private int _state;

        private static bool IsClosed(int state) => (state & ClosedFlag) != 0;

        private static bool IsPruning(int state) => (state & PruningFlag) != 0;

        private static int ActiveCount(int state) => state & CountMask;

        internal bool IsRunning => !IsClosed(Volatile.Read(ref _state));

        internal const int MaxActiveCount = CountMask;

        internal void SetActiveCountForTest(int count)
        {
            Debug.Assert(count >= 0 && count <= CountMask, "Count out of range.");
            Volatile.Write(ref _state, count);
        }

        internal Lease TryEnter()
        {
            SpinWait spinner = default;
            while (true)
            {
                int state = Volatile.Read(ref _state);
                if (IsClosed(state))
                {
                    return default;
                }
                if (IsPruning(state))
                {
                    spinner.SpinOnce();
                    continue;
                }
                if (ActiveCount(state) == CountMask)
                {
                    throw ADP.InvalidOperation("PoolPruningGuard active operation count overflow.");
                }
                if (Interlocked.CompareExchange(ref _state, state + 1, state) == state)
                {
                    return new Lease(this);
                }
            }
        }

        internal bool TryPrune(In_DbConnectionPool pool)
        {
            if (pool.ErrorOccurred || pool.Count != 0 ||
                Interlocked.CompareExchange(ref _state, PruningFlag, 0) != 0)
            {
                return false;
            }

            if (pool.ErrorOccurred || pool.Count != 0)
            {
                Volatile.Write(ref _state, 0);
                return false;
            }

            Volatile.Write(ref _state, ClosedFlag);

            try
            {
                pool.Shutdown();
            }
            catch (Exception e) when (ADP.IsCatchableExceptionType(e))
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "<prov.PoolPruningGuard.TryPrune|RES|CPOOL> {0}, Shutdown during prune failed: {1}", pool.Id, e);
            }
            return true;
        }

        internal bool TryClose()
        {
            SpinWait spinner = default;
            while (true)
            {
                int state = Volatile.Read(ref _state);
                if (IsClosed(state))
                {
                    return false;
                }
                if (IsPruning(state))
                {
                    spinner.SpinOnce();
                    continue;
                }
                if (Interlocked.CompareExchange(ref _state, state | ClosedFlag, state) == state)
                {
                    return true;
                }
            }
        }

        private void Release()
        {
            SpinWait spinner = default;
            while (true)
            {
                int state = Volatile.Read(ref _state);

                if (ActiveCount(state) == 0)
                {
                    Debug.Fail("PoolPruningGuard released more often than admitted.");
                    return;
                }

                if (Interlocked.CompareExchange(ref _state, state - 1, state) == state)
                {
                    return;
                }
                spinner.SpinOnce();
            }
        }

        internal struct Lease : IDisposable
        {
            private PoolPruningGuard? _guard;

            internal Lease(PoolPruningGuard guard) => _guard = guard;

            internal readonly bool IsActive => _guard is not null;

            public void Dispose() => Interlocked.Exchange(ref _guard, null)?.Release();
        }
    }
}
