using Contellation.General.Interfaces.Server;
using Core.Data.Common;
using Core.Data.ProviderBase;
using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Transactions;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class WaitHandleDbConnectionPool : In_DbConnectionPool
    {

        private static int _objectTypeCount;
        private readonly PoolPruningGuard _pruningGuard = new();

        public int Id => Interlocked.Increment(ref _objectTypeCount);

        private int _shutdownInitiated;


        internal sealed class PendingGetConnection
        {
            public PendingGetConnection(long dueTime, DbConnection owner, TaskCompletionSource<DbConnectionInternal> completion, TimeoutTimer timeout, PoolPruningGuard.Lease lease)
            {
                DueTime = dueTime;
                Owner = owner;
                Completion = completion;
                Timeout = timeout;
                _lease = lease;
            }
            public long DueTime { get; private set; }
            private PoolPruningGuard.Lease _lease;
            public void ReleaseLease() => _lease.Dispose();

            private int _claimed;

            public bool TryClaim() => Interlocked.CompareExchange(ref _claimed, 1, 0) == 0;

            public bool TryAbandon()
            {
                if (!TryClaim())
                {
                    return false;
                }
                ReleaseLease();
                return true;
            }
            public DbConnection Owner { get; private set; }
            public TaskCompletionSource<DbConnectionInternal> Completion { get; private set; }
            public TimeoutTimer Timeout { get; private set; }
        }

        private sealed class PoolWaitHandles
        {
            private readonly Semaphore _poolSemaphore;
            private readonly ManualResetEvent _errorEvent;

            private readonly Semaphore _creationSemaphore;

            private readonly WaitHandle[] _handlesWithCreate;
            private readonly WaitHandle[] _handlesWithoutCreate;

            internal PoolWaitHandles()
            {
                _poolSemaphore = new Semaphore(0, MAX_Q_SIZE);
                _errorEvent = new ManualResetEvent(false);
                _creationSemaphore = new Semaphore(1, 1);

                _handlesWithCreate = new WaitHandle[] { _poolSemaphore, _errorEvent, _creationSemaphore };
                _handlesWithoutCreate = new WaitHandle[] { _poolSemaphore, _errorEvent };
            }

            internal Semaphore CreationSemaphore
            {
                get { return _creationSemaphore; }
            }

            internal ManualResetEvent ErrorEvent
            {
                get { return _errorEvent; }
            }

            internal Semaphore PoolSemaphore
            {
                get { return _poolSemaphore; }
            }

            internal WaitHandle[] GetHandles(bool withCreate)
            {
                return withCreate ? _handlesWithCreate : _handlesWithoutCreate;
            }
        }

        internal class SemaphoreHolder : IDisposable
        {
            private readonly Semaphore _semaphore;

            internal bool Obtained { get; private set; }

            internal SemaphoreHolder(Semaphore semaphore, int timeout)
            {
                _semaphore = semaphore;
                Obtained = _semaphore.WaitOne(timeout);
            }

            public void Dispose()
            {
                if (Obtained)
                {
                    _semaphore.Release(1);
                }
            }
        }

        private const int MAX_Q_SIZE = 0x00100000;

        private const int SEMAPHORE_HANDLE = 0x0;
        private const int ERROR_HANDLE = 0x1;
        private const int CREATION_HANDLE = 0x2;
        private const int BOGUS_HANDLE = 0x3;

        private const int WAIT_ABANDONED = 0x80;

        private static readonly Random s_random = new Random(5101977); 

        private readonly int _cleanupWait;
        private readonly DbConnectionPoolIdentity _identity;

        private readonly SqlConnectionFactory _connectionFactory;
        private readonly DbConnectionPoolGroup _connectionPoolGroup;
        private readonly DbConnectionPoolGroupOptions _connectionPoolGroupOptions;
        private DbConnectionPoolProviderInfo _connectionPoolProviderInfo;

        private readonly ConcurrentDictionary<DbConnectionPoolAuthenticationContextKey, DbConnectionPoolAuthenticationContext> _pooledDbAuthenticationContexts;

        private readonly ConcurrentStack<DbConnectionInternal> _stackOld = new ConcurrentStack<DbConnectionInternal>();
        private readonly ConcurrentStack<DbConnectionInternal> _stackNew = new ConcurrentStack<DbConnectionInternal>();

        private readonly ConcurrentQueue<PendingGetConnection> _pendingOpens = new ConcurrentQueue<PendingGetConnection>();
        private int _pendingOpensWaiting = 0;

        private readonly WaitCallback _poolCreateRequest;

        internal int _waitCount;
        private readonly PoolWaitHandles _waitHandles;

        private readonly TimeProvider _timeProvider;
        private readonly BlockingPeriodErrorState _errorState;

        internal Timer _cleanupTimer;

        private readonly TransactedConnectionPool _transactedConnectionPool;

        private readonly List<DbConnectionInternal> _objectList;
        private int _totalObjects;

        // only created by DbConnectionPoolGroup.GetConnectionPool
        internal WaitHandleDbConnectionPool(
            SqlConnectionFactory connectionFactory,
            DbConnectionPoolGroup connectionPoolGroup,
            DbConnectionPoolIdentity identity,
            DbConnectionPoolProviderInfo connectionPoolProviderInfo,
            TimeProvider timeProvider = null,
            In_SqlClientMetrics metrics = null)
        {
            Debug.Assert(connectionPoolGroup != null, "null connectionPoolGroup");

            if (identity.IsRestricted)
            {
                throw ADP.InternalError(ADP.InternalErrorCode.AttemptingToPoolOnRestrictedToken);
            }

            lock (s_random)
            {
                TimeSpan idleTimeout = connectionPoolGroup.PoolGroupOptions.IdleTimeout;
                if (LocalAppContextSwitches.UseLegacyIdleTimeoutBehavior || idleTimeout == TimeSpan.Zero)
                {
                    _cleanupWait = s_random.Next(12, 24) * 10 * 1000; 
                }
                else
                {
                    long cleanupWaitMilliseconds = (long)idleTimeout.TotalMilliseconds / 2;
                    cleanupWaitMilliseconds = Math.Max(cleanupWaitMilliseconds, 1000);
                    _cleanupWait = cleanupWaitMilliseconds >= int.MaxValue ? int.MaxValue : (int)cleanupWaitMilliseconds;
                }
            }

            _connectionFactory = connectionFactory;
            Metrics = metrics ?? SqlClientDiagnostics.Metrics;
            _connectionPoolGroup = connectionPoolGroup;
            _connectionPoolGroupOptions = connectionPoolGroup.PoolGroupOptions;
            _connectionPoolProviderInfo = connectionPoolProviderInfo;
            _identity = identity;
            _timeProvider = timeProvider ?? TimeProvider.System;

            _waitHandles = new PoolWaitHandles();

            _errorState = new BlockingPeriodErrorState(
                Id,
                errorEvent: _waitHandles.ErrorEvent,
                timeProvider: _timeProvider);

            _objectList = new List<DbConnectionInternal>(MaxPoolSize);

            _pooledDbAuthenticationContexts = new ConcurrentDictionary<DbConnectionPoolAuthenticationContextKey, DbConnectionPoolAuthenticationContext>(concurrencyLevel: 4 * Environment.ProcessorCount /* default value in ConcurrentDictionary*/,
                                                                                                                                                        capacity: 2);

            _transactedConnectionPool = new TransactedConnectionPool(this, Metrics);

            _poolCreateRequest = new WaitCallback(PoolCreateRequest); // used by CleanupCallback
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DbConnectionPool|RES|CPOOL> {0}, Constructed.", Id);

        }

        private int CreationTimeout
        {
            get { return PoolGroupOptions.CreationTimeout; }
        }

        public int Count => _totalObjects;

        /// <inheritdoc/>
        public int IdleCount => _stackNew.Count + _stackOld.Count;

        public SqlConnectionFactory ConnectionFactory => _connectionFactory;

        /// <inheritdoc/>
        public In_SqlClientMetrics Metrics { get; }

        public bool ErrorOccurred => _errorState.HasError;

        private bool HasTransactionAffinity => PoolGroupOptions.HasTransactionAffinity;

        public TimeSpan LoadBalanceTimeout => PoolGroupOptions.LoadBalanceTimeout;

        private bool NeedToReplenish
        {
            get
            {
                if (!IsRunning)
                {
                    return false;
                }

                int totalObjects = Count;

                if (totalObjects >= MaxPoolSize)
                {
                    return false;
                }

                if (totalObjects < MinPoolSize)
                {
                    return true;
                }

                int freeObjects = IdleCount;
                int waitingRequests = _waitCount;
                bool needToReplenish = (freeObjects < waitingRequests) || ((freeObjects == waitingRequests) && (totalObjects > 1));

                return needToReplenish;
            }
        }

        public DbConnectionPoolIdentity Identity => _identity;

        public bool IsRunning => _pruningGuard.IsRunning;

        internal int MaxPoolSize => PoolGroupOptions.MaxPoolSize;

        internal int MinPoolSize => PoolGroupOptions.MinPoolSize;

        public DbConnectionPoolGroup PoolGroup => _connectionPoolGroup;

        public DbConnectionPoolGroupOptions PoolGroupOptions => _connectionPoolGroupOptions;

        public DbConnectionPoolProviderInfo ProviderInfo => _connectionPoolProviderInfo;

        public ConcurrentDictionary<DbConnectionPoolAuthenticationContextKey, DbConnectionPoolAuthenticationContext> AuthenticationContexts => _pooledDbAuthenticationContexts;

        public bool UseLoadBalancing => PoolGroupOptions.UseLoadBalancing;

        private bool UsingIntegrateSecurity => DbConnectionPoolIdentity.NoIdentity != _identity;

        public TransactedConnectionPool TransactedConnectionPool => _transactedConnectionPool;

#nullable enable annotations
        internal void CleanupCallback(object? state)
        {
            if (!IsRunning)
            {
                return;
            }

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.CleanupCallback|RES|INFO|CPOOL> {0}", Id);

            bool idleEvictionEnabled =
                LocalAppContextSwitches.UseLegacyIdleTimeoutBehavior ||
                PoolGroupOptions.IdleTimeout != TimeSpan.Zero;

            while (idleEvictionEnabled && Count > MinPoolSize)
            {
                if (_waitHandles.PoolSemaphore.WaitOne(0, false))
                {
                    DbConnectionInternal obj;

                    if (_stackOld.TryPop(out obj))
                    {
                        Debug.Assert(obj != null, "null connection is not expected");


                        Metrics.ExitFreeConnection();

                        bool shouldDestroy = true;
                        lock (obj)
                        {    
                            if (obj.IsTransactionRoot)
                            {
                                shouldDestroy = false;
                            }
                        }

                        if (shouldDestroy)
                        {
                            DestroyObject(obj);
                        }
                        else
                        {
                            obj.SetInStasis();
                        }
                    }
                    else
                    {
                        _waitHandles.PoolSemaphore.Release(1);
                        break;
                    }
                }
                else
                {
                    break;
                }
            }

            if (idleEvictionEnabled && _waitHandles.PoolSemaphore.WaitOne(0, false))
            {
                for (; ; )
                {
                    DbConnectionInternal obj;

                    if (!_stackNew.TryPop(out obj))
                    {
                        break;
                    }

                    Debug.Assert(obj != null, "null connection is not expected");
                    SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.CleanupCallback|RES|INFO|CPOOL> {0}, ChangeStacks={1}", Id, obj.ObjectID);
                    Debug.Assert(!obj.IsEmancipated, "pooled object not in pool");
                    Debug.Assert(obj.CanBePooled, "pooled object is not poolable");

                    _stackOld.Push(obj);
                }
                _waitHandles.PoolSemaphore.Release(1);
            }

            QueuePoolCreateRequest();
        }
#nullable restore annotations

        public void Clear()
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.Clear|RES|CPOOL> {0}, Clearing.", Id);
            DbConnectionInternal obj;

            lock (_objectList)
            {
                int count = _objectList.Count;

                for (int i = 0; i < count; ++i)
                {
                    obj = _objectList[i];

                    if (obj != null)
                    {
                        obj.DoNotPoolThisConnection();
                    }
                }
            }

            while (_stackNew.TryPop(out obj))
            {
                Debug.Assert(obj != null, "null connection is not expected");

                Metrics.ExitFreeConnection();
                DestroyObject(obj);
            }
            while (_stackOld.TryPop(out obj))
            {
                Debug.Assert(obj != null, "null connection is not expected");

                Metrics.ExitFreeConnection();
                DestroyObject(obj);
            }

            // Finally, reclaim everything that's emancipated (which, because
            // it's been doomed, will cause it to be disposed of as well)
            ReclaimEmancipatedObjects();
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.Clear|RES|CPOOL> {0}, Cleared.", Id);
        }

        private Timer CreateCleanupTimer() =>
            ADP.UnsafeCreateTimer(
                new TimerCallback(CleanupCallback),
                null,
                _cleanupWait,
                _cleanupWait);

        private DbConnectionInternal CreateObject(DbConnection owningObject, DbConnectionInternal oldConnection, TimeoutTimer timeout)
        {
            DbConnectionInternal newObj = null;

            try
            {
                newObj = _connectionFactory.CreatePooledConnection(
                    owningObject,
                    this,
                    timeout);

                lock (_objectList)
                {
                    if ((oldConnection != null) && (oldConnection.Pool == this))
                    {
                        if (_objectList.Remove(oldConnection))
                        {
                            Metrics.ExitPooledConnection();
                        }
                    }
                    _objectList.Add(newObj);
                    _totalObjects = _objectList.Count;

                    Metrics.EnterPooledConnection();
                }

                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.CreateObject|RES|CPOOL> {0}, Connection {1}, Added to pool.", Id, newObj?.ObjectID);

                _errorState.Clear();
            }
            catch (Exception e) when (ADP.IsCatchableExceptionType(e))
            {
                ADP.TraceExceptionWithoutRethrow(e);

                if (!_connectionPoolGroup.IsBlockingPeriodEnabled())
                {
                    throw;
                }

                if (newObj?.IsConnectionAlive() == true)
                {
                    newObj.Dispose();
                }

                newObj = null; 

                _errorState.Enter(e);

                throw;
            }
            return newObj;
        }

        private void DeactivateObject(DbConnectionInternal obj)
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DeactivateObject|RES|CPOOL> {0}, Connection {1}, Deactivating.", Id, obj.ObjectID);
            obj.DeactivateConnection();

            bool returnToGeneralPool = false;
            bool destroyObject = false;
            bool rootTxn = false;

            if (obj.IsConnectionDoomed)
            {
                destroyObject = true;
            }
            else
            {
                lock (obj)
                {

                    if (!IsRunning)
                    {
                        if (obj.IsTransactionRoot)
                        {
                            obj.SetInStasis();
                            rootTxn = true;
                        }
                        else
                        {
                            destroyObject = true;
                        }
                    }
                    else
                    {
                        if (obj.IsTransactionRoot && obj.Pool == null)
                        {
                            obj.SetInStasis();
                            rootTxn = true;
                        }
                        else if (obj.CanBePooled)
                        {

                            Transaction transaction = obj.EnlistedTransaction;
                            if (transaction != null)
                            {
                                Debug.Assert(_transactedConnectionPool != null, "Transacted connection pool was not expected to be null.");
                                _transactedConnectionPool.PutTransactedObject(transaction, obj);
                                rootTxn = true;
                            }
                            else
                            {
                                returnToGeneralPool = true;
                            }
                        }
                        else
                        {
                            if (obj.IsTransactionRoot && !obj.IsConnectionDoomed)
                            {
                                obj.SetInStasis();
                                rootTxn = true;
                            }
                            else
                            {
                                destroyObject = true;
                            }
                        }
                    }
                }
            }

            if (returnToGeneralPool)
            {
                Debug.Assert(destroyObject == false);
                PutNewObject(obj);
            }
            else if (destroyObject)
            {
                DestroyObject(obj);
                QueuePoolCreateRequest();
            }

            Debug.Assert(rootTxn == true || returnToGeneralPool == true || destroyObject == true);
        }

        private void DestroyObject(DbConnectionInternal obj)
        {
            if (obj.IsTxRootWaitingForTxEnd)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DestroyObject|RES|CPOOL> {0}, Connection {1}, Has Delegated Transaction, waiting to Dispose.", Id, obj.ObjectID);
            }
            else
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DestroyObject|RES|CPOOL> {0}, Connection {1}, Removing from pool.", Id, obj.ObjectID);
                bool removed = false;
                lock (_objectList)
                {
                    removed = _objectList.Remove(obj);
                    Debug.Assert(removed, "attempt to DestroyObject not in list");
                    _totalObjects = _objectList.Count;
                }

                if (removed)
                {
                    SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DestroyObject|RES|CPOOL> {0}, Connection {1}, Removed from pool.", Id, obj.ObjectID);

                    Metrics.ExitPooledConnection();
                }
                obj.Dispose();
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.DestroyObject|RES|CPOOL> {0}, Connection {1}, Disposed.", Id, obj.ObjectID);

                Metrics.HardDisconnectRequest();
            }
        }

        private void WaitForPendingOpen()
        {
            Debug.Assert(!Thread.CurrentThread.IsThreadPoolThread, "This thread may block for a long time.  Threadpool threads should not be used.");

            PendingGetConnection next;

            do
            {
                bool started = false;

                try
                {
                    started = Interlocked.CompareExchange(ref _pendingOpensWaiting, 1, 0) == 0;
                    if (!started)
                    {
                        return;
                    }

                    while (_pendingOpens.TryDequeue(out next))
                    {
                        if (!next.TryClaim())
                        {
                            continue;
                        }

                        if (next.Completion.Task.IsCompleted)
                        {
                            next.ReleaseLease();
                            continue;
                        }

                        uint delay;
                        if (next.DueTime == Timeout.Infinite)
                        {
                            delay = unchecked((uint)Timeout.Infinite);
                        }
                        else
                        {
                            delay = (uint)Math.Max(ADP.TimerRemainingMilliseconds(next.DueTime), 0);
                        }

                        DbConnectionInternal connection = null;
                        bool timeout = false;
                        Exception caughtException = null;

                        try
                        {
                            ADP.SetCurrentTransaction(next.Completion.Task.AsyncState as Transaction);
                            timeout = !TryGetConnection(
                                next.Owner,
                                delay,
                                allowCreate: true,
                                onlyOneCheckConnection: false,
                                next.Timeout,
                                out connection);
                        }
                        catch (Exception e)
                        {
                            caughtException = e;
                        }

                        try
                        {
                            if (caughtException != null)
                            {
                                next.Completion.TrySetException(caughtException);
                            }
                            else if (timeout)
                            {
                                next.Completion.TrySetException(ADP.ExceptionWithStackTrace(ADP.PooledOpenTimeout()));
                            }
                            else
                            {
                                Debug.Assert(connection != null, "connection should never be null in success case");
                                if (!next.Completion.TrySetResult(connection))
                                {
                                    ReturnInternalConnection(connection, next.Owner);
                                }
                            }
                        }
                        finally
                        {
                            next.ReleaseLease();
                        }
                    }
                }
                finally
                {
                    if (started)
                    {
                        Interlocked.Exchange(ref _pendingOpensWaiting, 0);
                    }
                }
            } while (_pendingOpens.TryPeek(out next));
        }

        internal static uint ResolvePoolWaitTimeoutMs(TimeoutTimer timeout, int creationTimeoutMs)
        {
            if (LocalAppContextSwitches.UseOverallConnectTimeoutForPoolWait)
            {
                return timeout.IsInfinite
                    ? unchecked((uint)Timeout.Infinite)
                    : (uint)timeout.MillisecondsRemainingInt;
            }

            uint legacy = (uint)creationTimeoutMs;
            return legacy == 0 ? unchecked((uint)Timeout.Infinite) : legacy;
        }

        public bool TryGetConnection(DbConnection owningObject, TaskCompletionSource<DbConnectionInternal> taskCompletionSource, TimeoutTimer timeout, out DbConnectionInternal connection)
        {
            PoolPruningGuard.Lease lease = _pruningGuard.TryEnter();
            if (!lease.IsActive)
            {
                connection = null;
                return true;
            }
            try
            {
                return TryGetConnectionCore(owningObject, taskCompletionSource, timeout, out connection, ref lease);
            }
            finally
            {
                lease.Dispose();
            }
        }

        private bool TryGetConnectionCore(DbConnection owningObject, TaskCompletionSource<DbConnectionInternal> taskCompletionSource, TimeoutTimer timeout, out DbConnectionInternal connection, ref PoolPruningGuard.Lease lease)
        {
            uint waitForMultipleObjectsTimeout = 0;
            bool allowCreate = false;

            if (taskCompletionSource == null)
            {
                waitForMultipleObjectsTimeout = ResolvePoolWaitTimeoutMs(timeout, CreationTimeout);
                allowCreate = true;
            }

            if (!IsRunning)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Pool is not running.", Id);
                connection = null;
                return true;
            }

            bool onlyOneCheckConnection = true;
            if (TryGetConnection(owningObject, waitForMultipleObjectsTimeout, allowCreate, onlyOneCheckConnection, timeout, out connection))
            {
                return true;
            }
            else if (taskCompletionSource == null)
            {
                return true;
            }

            if (!IsRunning)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Pool is not running after inner TryGetConnection; short-circuit async path.", Id);
                connection = null;
                return true;
            }

            long dueTime;
            if (LocalAppContextSwitches.UseOverallConnectTimeoutForPoolWait)
            {
                dueTime = timeout.IsInfinite ? Timeout.Infinite : timeout.ExpirationTicks;
            }
            else
            {
                dueTime = CreationTimeout == 0
                    ? Timeout.Infinite
                    : ADP.TimerCurrent() + ADP.TimerFromSeconds(CreationTimeout / 1000);
            }

            var pendingGetConnection =
                new PendingGetConnection(
                    dueTime,
                    owningObject,
                    taskCompletionSource,
                    timeout,
                    lease);
            _pendingOpens.Enqueue(pendingGetConnection);
            lease = default;

            if (_pendingOpensWaiting == 0)
            {
                try
                {
                    Thread waitOpenThread = new Thread(WaitForPendingOpen);
                    waitOpenThread.IsBackground = true;
                    waitOpenThread.Start();
                }
                catch (Exception e)
                {
                    pendingGetConnection.TryAbandon();
                    taskCompletionSource.TrySetException(e);
                    throw;
                }
            }

            connection = null;
            return false;
        }

#if NETFRAMEWORK
        [SuppressMessage("Microsoft.Reliability", "CA2001:AvoidCallingProblematicMethods")] // copied from Triaged.cs
#endif
        private bool TryGetConnection(DbConnection owningObject, uint waitForMultipleObjectsTimeout, bool allowCreate, bool onlyOneCheckConnection, TimeoutTimer timeout, out DbConnectionInternal connection)
        {
            DbConnectionInternal obj = null;
            Transaction transaction = null;

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Getting connection.", Id);

            if (HasTransactionAffinity)
            {
                obj = GetFromTransactedPool(out transaction);
            }

            if (obj == null)
            {
                Interlocked.Increment(ref _waitCount);

                do
                {
                    int waitResult = BOGUS_HANDLE;
                    try
                    {
                        waitResult = WaitHandle.WaitAny(_waitHandles.GetHandles(allowCreate), unchecked((int)waitForMultipleObjectsTimeout));


                        switch (waitResult)
                        {
                            case WaitHandle.WaitTimeout:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Wait timed out.", Id);
                                Interlocked.Decrement(ref _waitCount);
                                connection = null;
                                return false;

                            case ERROR_HANDLE:
                                // Throw the error that PoolCreateRequest stashed.
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Errors are set.", Id);
                                Interlocked.Decrement(ref _waitCount);
                                _errorState.ThrowIfActive();
                                Interlocked.Increment(ref _waitCount);
                                break;

                            case CREATION_HANDLE:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Creating new connection.", Id);
                                try
                                {
                                    obj = UserCreateRequest(owningObject, timeout);
                                }
                                catch
                                {
                                    if (obj == null)
                                    {
                                        Interlocked.Decrement(ref _waitCount);
                                    }
                                    throw;
                                }
                                finally
                                {
                                    if (obj != null)
                                    {
                                        Interlocked.Decrement(ref _waitCount);
                                    }
                                }

                                if (obj == null)
                                {
                                    if (Count >= MaxPoolSize && MaxPoolSize != 0)
                                    {
                                        if (!ReclaimEmancipatedObjects())
                                        {
                                            // modify handle array not to wait on creation mutex anymore
                                            Debug.Assert(2 == CREATION_HANDLE, "creation handle changed value");
                                            allowCreate = false;
                                        }
                                    }
                                }
                                break;

                            case SEMAPHORE_HANDLE:
                                Interlocked.Decrement(ref _waitCount);
                                obj = GetFromGeneralPool();

                                bool isIdleExpired = obj != null && IsIdleExpired(obj);
                                if ((obj != null) && (isIdleExpired || !obj.IsConnectionAlive()))
                                {
                                    string reason = isIdleExpired ? "idle-expired" : "found dead";
                                    SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Connection {1}, {2} and removed.", Id, obj.ObjectID, reason);
                                    DestroyObject(obj);
                                    obj = null;     // Setting to null in case creating a new object fails

                                    if (onlyOneCheckConnection)
                                    {
                                        using SemaphoreHolder semaphoreHolder = new(_waitHandles.CreationSemaphore, unchecked((int)waitForMultipleObjectsTimeout));
                                        if (semaphoreHolder.Obtained)
                                        {
                                            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Creating new connection.", Id);
                                            obj = UserCreateRequest(owningObject, timeout);
                                        }
                                        else
                                        {
                                            // Timeout waiting for creation semaphore - return null
                                            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Wait timed out.", Id);
                                            connection = null;
                                            return false;
                                        }
                                    }
                                }
                                break;

                            case WAIT_ABANDONED + SEMAPHORE_HANDLE:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Semaphore handle abandonded.", Id);
                                Interlocked.Decrement(ref _waitCount);
                                throw new AbandonedMutexException(SEMAPHORE_HANDLE, _waitHandles.PoolSemaphore);

                            case WAIT_ABANDONED + ERROR_HANDLE:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Error handle abandonded.", Id);
                                Interlocked.Decrement(ref _waitCount);
                                throw new AbandonedMutexException(ERROR_HANDLE, _waitHandles.ErrorEvent);

                            case WAIT_ABANDONED + CREATION_HANDLE:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, Creation handle abandoned.", Id);
                                Interlocked.Decrement(ref _waitCount);
                                throw new AbandonedMutexException(CREATION_HANDLE, _waitHandles.CreationSemaphore);

                            default:
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetConnection|RES|CPOOL> {0}, WaitForMultipleObjects={1}", Id, waitResult);
                                Interlocked.Decrement(ref _waitCount);
                                throw ADP.InternalError(ADP.InternalErrorCode.UnexpectedWaitAnyResult);
                        }
                    }
                    finally
                    {
                        if (CREATION_HANDLE == waitResult)
                        {
                            _waitHandles.CreationSemaphore.Release(1);
                        }
                    }

                    if (obj != null && obj.IsAccessTokenExpired)
                    {
                        DestroyObject(obj);
                        obj = null;
                    }
                } while (obj == null);
            }

            if (obj != null)
            {
                Metrics.SoftConnectRequest();
                PrepareConnection(owningObject, obj, transaction, timeout);
            }

            connection = obj;

            return true;
        }

        private void PrepareConnection(DbConnection owningObject, DbConnectionInternal obj, Transaction transaction, TimeoutTimer timeout)
        {
            lock (obj)
            {   
                obj.PostPop(owningObject);
            }
            try
            {
                obj.ActivateConnection(transaction, timeout);
            }
            catch
            {
                this.ReturnInternalConnection(obj, owningObject);
                throw;
            }
        }

        public DbConnectionInternal ReplaceConnection(DbConnection owningObject, DbConnectionInternal oldConnection, TimeoutTimer timeout)
        {
            using PoolPruningGuard.Lease lease = _pruningGuard.TryEnter();
            if (!lease.IsActive)
            {
                return null;
            }
            return ReplaceConnectionCore(owningObject, oldConnection, timeout);
        }

        private DbConnectionInternal ReplaceConnectionCore(DbConnection owningObject, DbConnectionInternal oldConnection, TimeoutTimer timeout)
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.ReplaceConnection|RES|CPOOL> {0}, replacing connection.", Id);
            DbConnectionInternal newConnection = UserCreateRequest(owningObject, timeout, oldConnection);

            if (newConnection != null)
            {
                Metrics.SoftConnectRequest();
                PrepareConnection(owningObject, newConnection, oldConnection.EnlistedTransaction, timeout);

                if (oldConnection.Pool is { } ownerPool && !ReferenceEquals(ownerPool, this))
                {
                    oldConnection.DoomThisConnection();
                    ownerPool.ReturnInternalConnection(oldConnection, owningObject);
                    SqlClientEventSource.Log.TryPoolerTraceEvent(
                        "<prov.DbConnectionPool.ReplaceConnection|RES|CPOOL> {0}, "
                            + "Replaced old {1} from pool {2} with new {3}.",
                        Id,
                        oldConnection.ObjectID,
                        ownerPool.Id,
                        newConnection.ObjectID);
                    return newConnection;
                }

                oldConnection.DeactivateConnection();
                oldConnection.Dispose();

                Metrics.SoftDisconnectRequest();
                Metrics.HardDisconnectRequest();
            }

            return newConnection;
        }

        private DbConnectionInternal GetFromGeneralPool()
        {
            DbConnectionInternal obj = null;

            if (!_stackNew.TryPop(out obj))
            {
                if (!_stackOld.TryPop(out obj))
                {
                    obj = null;
                }
                else
                {
                    Debug.Assert(obj != null, "null connection is not expected");
                }
            }
            else
            {
                Debug.Assert(obj != null, "null connection is not expected");
            }


            if (obj != null)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetFromGeneralPool|RES|CPOOL> {0}, Connection {1}, Popped from general pool.", Id, obj.ObjectID);

                Metrics.ExitFreeConnection();
            }
            return obj;
        }

        private DbConnectionInternal GetFromTransactedPool(out Transaction transaction)
        {
            transaction = ADP.GetCurrentTransaction();
            DbConnectionInternal obj = null;

            if (transaction != null && _transactedConnectionPool != null)
            {
                obj = _transactedConnectionPool.GetTransactedObject(transaction);

                if (obj != null)
                {
                    SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetFromTransactedPool|RES|CPOOL> {0}, Connection {1}, Popped from transacted pool.", Id, obj.ObjectID);

                    Metrics.ExitFreeConnection();

                    if (obj.IsTransactionRoot)
                    {
                        try
                        {
                            obj.IsConnectionAlive(true);
                        }
                        catch
                        {
                            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetFromTransactedPool|RES|CPOOL> {0}, Connection {1}, found dead and removed.", Id, obj.ObjectID);
                            DestroyObject(obj);
                            throw;
                        }
                    }
                    else if (!obj.IsConnectionAlive())
                    {
                        SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.GetFromTransactedPool|RES|CPOOL> {0}, Connection {1}, found dead and removed.", Id, obj.ObjectID);
                        DestroyObject(obj);
                        obj = null;
                    }
                }
            }
            return obj;
        }

        private void PoolCreateRequest(object state)
        {
            long scopeID = SqlClientEventSource.Log.TryPoolerScopeEnterEvent("<prov.DbConnectionPool.PoolCreateRequest|RES|INFO|CPOOL> {0}", Id);
            try
            {
                if (IsRunning)
                {
                    if (!_pendingOpens.IsEmpty && _pendingOpensWaiting == 0)
                    {
                        Thread waitOpenThread = new Thread(WaitForPendingOpen);
                        waitOpenThread.IsBackground = true;
                        waitOpenThread.Start();
                    }

                    ReclaimEmancipatedObjects();

                    if (!ErrorOccurred)
                    {
                        if (NeedToReplenish)
                        {
                            if (UsingIntegrateSecurity && !_identity.Equals(DbConnectionPoolIdentity.GetCurrent()))
                            {
                                return;
                            }

                            try
                            {
                                using SemaphoreHolder semaphoreHolder = new(_waitHandles.CreationSemaphore, CreationTimeout);

                                if (semaphoreHolder.Obtained)
                                {
                                    DbConnectionInternal newObj;

                                    if (!ErrorOccurred)
                                    {
                                        while (NeedToReplenish)
                                        {
                                            try
                                            {
                                                TimeoutTimer replenishTimeout = TimeoutTimer.StartNew(
                                                    TimeSpan.FromMilliseconds(CreationTimeout));
                                                newObj = CreateObject(owningObject: null, oldConnection: null, timeout: replenishTimeout);
                                            }
                                            catch
                                            {
                                                break;
                                            }
                                            if (newObj != null)
                                            {
                                                PutNewObject(newObj);
                                            }
                                            else
                                            {
                                                break;
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    QueuePoolCreateRequest();
                                }
                            }
                            catch (Exception e) when (ADP.IsCatchableExceptionType(e))
                            {
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.PoolCreateRequest|RES|CPOOL> {0}, PoolCreateRequest called CreateConnection which threw an exception: {1}", Id, e);
                            }
                        }
                    }
                }
            }
            finally
            {
                if (state is PoolPruningGuard.Lease lease)
                {
                    lease.Dispose();
                }
                SqlClientEventSource.Log.TryPoolerScopeLeaveEvent(scopeID);
            }
        }

        private void PutNewObject(DbConnectionInternal obj)
        {
            Debug.Assert(obj != null, "why are we adding a null object to the pool?");

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.PutNewObject|RES|CPOOL> {0}, Connection {1}, Pushing to general pool.", Id, obj.ObjectID);

            if (!LocalAppContextSwitches.UseLegacyIdleTimeoutBehavior &&
                PoolGroupOptions.IdleTimeout != TimeSpan.Zero)
            {
                obj.SetReturnedTime();
            }
            _stackNew.Push(obj);
            _waitHandles.PoolSemaphore.Release(1);

            Metrics.EnterFreeConnection();

        }

        private bool IsIdleExpired(DbConnectionInternal obj)
        {
            TimeSpan idleTimeout = PoolGroupOptions.IdleTimeout;
            return !LocalAppContextSwitches.UseLegacyIdleTimeoutBehavior &&
                   idleTimeout != TimeSpan.Zero &&
                   DateTime.UtcNow - obj.ReturnedTime > idleTimeout;
        }

        public void ReturnInternalConnection(DbConnectionInternal obj, DbConnection owningObject)
        {
            Debug.Assert(obj != null, "null obj?");

            Metrics.SoftDisconnectRequest();


            lock (obj)
            {
                obj.PrePush(owningObject);
            }

            DeactivateObject(obj);
        }

        public void PutObjectFromTransactedPool(DbConnectionInternal obj)
        {
            Debug.Assert(obj != null, "null pooledObject?");
            Debug.Assert(obj.EnlistedTransaction == null, "pooledObject is still enlisted?");

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.PutObjectFromTransactedPool|RES|CPOOL> {0}, Connection {1}, Transaction has ended.", Id, obj.ObjectID);

            if (IsRunning && obj.CanBePooled)
            {
                obj.ResetConnection();
                PutNewObject(obj);
            }
            else
            {
                DestroyObject(obj);
                QueuePoolCreateRequest();
            }
        }

        private void QueuePoolCreateRequest()
        {
            if (!IsRunning)
            {
                return;
            }

            PoolPruningGuard.Lease lease = _pruningGuard.TryEnter();
            if (!lease.IsActive)
            {
                return;
            }

            bool queued = false;
            try
            {
                queued = ThreadPool.QueueUserWorkItem(_poolCreateRequest, lease);
            }
            finally
            {
                if (!queued)
                {
                    lease.Dispose();
                }
            }
        }

        private bool ReclaimEmancipatedObjects()
        {
            bool emancipatedObjectFound = false;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.ReclaimEmancipatedObjects|RES|CPOOL> {0}", Id);
            List<DbConnectionInternal> reclaimedObjects = new List<DbConnectionInternal>();
            int count;

            lock (_objectList)
            {
                count = _objectList.Count;

                for (int i = 0; i < count; ++i)
                {
                    DbConnectionInternal obj = _objectList[i];

                    if (obj != null)
                    {
                        bool locked = false;

                        try
                        {
                            Monitor.TryEnter(obj, ref locked);

                            if (locked)
                            {
                                if (obj.IsEmancipated)
                                {
                                    obj.PrePush(null);
                                    reclaimedObjects.Add(obj);
                                }
                            }
                        }
                        finally
                        {
                            if (locked)
                            {
                                Monitor.Exit(obj);
                            }
                        }
                    }
                }
            }

            count = reclaimedObjects.Count;

            for (int i = 0; i < count; ++i)
            {
                DbConnectionInternal obj = reclaimedObjects[i];
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.ReclaimEmancipatedObjects|RES|CPOOL> {0}, Connection {1}, Reclaiming.", Id, obj.ObjectID);

                Metrics.ReclaimedConnectionRequest();

                Metrics.SoftDisconnectRequest();

                emancipatedObjectFound = true;

                obj.DetachCurrentTransactionIfEnded();
                DeactivateObject(obj);
            }
            return emancipatedObjectFound;
        }

        public void Startup()
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.Startup|RES|INFO|CPOOL> {0}, CleanupWait={1}", Id, _cleanupWait);

            if (!IsRunning)
            {
                return;
            }

            _cleanupTimer = CreateCleanupTimer();

            if (NeedToReplenish)
            {
                QueuePoolCreateRequest();
            }
        }

        public bool TryPrune() => _pruningGuard.TryPrune(this);

        public void Shutdown()
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.Shutdown|RES|INFO|CPOOL> {0}", Id);

            _pruningGuard.TryClose();
            if (Interlocked.Exchange(ref _shutdownInitiated, 1) != 0)
            {
                return;
            }

            Timer cleanup = Interlocked.Exchange(ref _cleanupTimer, null);
            cleanup?.Dispose();

        }

        public void TransactionEnded(Transaction transaction, DbConnectionInternal transactedObject)
        {
            Debug.Assert(transaction != null, "null transaction?");
            Debug.Assert(transactedObject != null, "null transactedObject?");

            // Note: connection may still be associated with transaction due to Explicit Unbinding requirement.
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactionEnded|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Transaction Completed", Id, transaction.GetHashCode(), transactedObject.ObjectID);

            TransactedConnectionPool transactedConnectionPool = _transactedConnectionPool;
            if (transactedConnectionPool != null)
            {
                transactedConnectionPool.TransactionEnded(transaction, transactedObject);
            }
        }

        private DbConnectionInternal UserCreateRequest(DbConnection owningObject, TimeoutTimer timeout, DbConnectionInternal oldConnection = null)
        {

            DbConnectionInternal obj = null;
            _errorState.ThrowIfActive();

            if ((oldConnection != null) || (Count < MaxPoolSize) || (0 == MaxPoolSize))
            {

                if ((oldConnection != null) || (Count & 0x1) == 0x1 || !ReclaimEmancipatedObjects())
                {
                    obj = CreateObject(owningObject, oldConnection, timeout);
                }
            }
            return obj;
        }
    }
}
