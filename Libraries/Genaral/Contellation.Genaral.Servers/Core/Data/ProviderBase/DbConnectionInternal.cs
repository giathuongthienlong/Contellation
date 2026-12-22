using Contellation.General.Event.Server;
using Contellation.General.Interfaces.Server;
using Core.Data.Common;
using Core.Data.SqlClient;
using Core.Data.SqlClient.ConnectionPool;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Transactions;

namespace Core.Data.ProviderBase
{
    internal abstract class DbConnectionInternal
    {
        #region Fields
        internal static readonly StateChangeEventArgs StateChangeClosed = new StateChangeEventArgs(
            ConnectionState.Open,
            ConnectionState.Closed);
        internal static readonly StateChangeEventArgs StateChangeOpen = new StateChangeEventArgs(
            ConnectionState.Closed,
            ConnectionState.Open);

        private static int _objectTypeCount;

        private readonly int _objectId = Interlocked.Increment(ref _objectTypeCount);

        private readonly WeakReference<DbConnection> _owningObject = new WeakReference<DbConnection>(null, false);

        private bool _cannotBePooled;

        private Transaction _enlistedTransaction;

        private Transaction _enlistedTransactionOriginal;

        private int _pooledCount;

        private TransactionCompletedEventHandler _transactionCompletedEventHandler = null;

        #endregion

        protected DbConnectionInternal() : this(ConnectionState.Open, true, false)
        {
        }

        protected DbConnectionInternal(In_SqlClientMetrics metrics) : this(ConnectionState.Open, true, false, metrics)
        {
        }

        internal DbConnectionInternal(ConnectionState state, bool hidePassword, bool allowSetConnectionString)
            : this(state, hidePassword, allowSetConnectionString, metrics: null)
        {
        }

        internal DbConnectionInternal(ConnectionState state, bool hidePassword, bool allowSetConnectionString, In_SqlClientMetrics metrics)
        {
            AllowSetConnectionString = allowSetConnectionString;
            ShouldHidePassword = hidePassword;
            State = state;
            CreateTime = DateTime.UtcNow;
            ReturnedTime = CreateTime;
            Metrics = metrics ?? SqlClientDiagnostics.Metrics;
        }

        #region Properties

        internal DateTime CreateTime { get; }

        internal DateTime ReturnedTime { get; set; }

        internal int ClearGeneration { get; set; }

        internal bool AllowSetConnectionString { get; }

        internal bool CanBePooled => !IsConnectionDoomed && !_cannotBePooled && !_owningObject.TryGetTarget(out _);

        internal virtual bool IsAccessTokenExpired => false;

        internal bool IsEmancipated
        {
            get
            {

                return !IsTxRootWaitingForTxEnd && (_pooledCount < 1) && !_owningObject.TryGetTarget(out _);
            }
        }

        internal bool IsInPool
        {
            get
            {
                Debug.Assert(_pooledCount <= 1 && _pooledCount >= -1, "Pooled count for object is invalid");
                return _pooledCount == 1;
            }
        }

        internal virtual bool IsTransactionRoot => false;

        internal bool IsTxRootWaitingForTxEnd { get; private set; }

        internal int ObjectID => _objectId;

        internal In_DbConnectionPool Pool { get; private set; }

        internal In_SqlClientMetrics Metrics { get; }

        public abstract string ServerVersion { get; }

        public virtual ConnectionCapabilities Capabilities => null;

        public virtual string ServerVersionNormalized
        {
            get => throw ADP.NotSupported();
        }

        public bool ShouldHidePassword { get; }

        public ConnectionState State { get; }

        protected internal Transaction EnlistedTransaction
        {
            get
            {
                return _enlistedTransaction;
            }
            set
            {
                Transaction currentEnlistedTransaction = _enlistedTransaction;
                if ((currentEnlistedTransaction == null && value != null) ||
                    (currentEnlistedTransaction != null && !currentEnlistedTransaction.Equals(value)))
                {
                    Transaction valueClone = null;
                    Transaction previousTransactionClone = null;
                    try
                    {
                        if (value != null)
                        {
                            valueClone = value.Clone();
                        }


                        lock (this)
                        {
                            previousTransactionClone = Interlocked.Exchange(ref _enlistedTransaction, valueClone);
                            _enlistedTransactionOriginal = value;
                            value = valueClone;
                            valueClone = null; // we've stored it, don't dispose it.
                        }
                    }
                    finally
                    {
                        if (previousTransactionClone != null && !ReferenceEquals(previousTransactionClone, _enlistedTransaction))
                        {
                            previousTransactionClone.Dispose();
                        }
                        if (valueClone != null && !ReferenceEquals(valueClone, _enlistedTransaction))
                        {
                            valueClone.Dispose();
                        }
                    }


                    if (value != null)
                    {
                        SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.set_EnlistedTransaction|RES|CPOOL> {0}, Transaction {1}, Enlisting.", ObjectID, value.GetHashCode());
                        TransactionOutcomeEnlist(value);
                    }
                }
            }
        }

        protected bool EnlistedTransactionDisposed
        {
            get
            {
                try
                {
                    bool disposed;

                    Transaction currentEnlistedTransactionOriginal = _enlistedTransactionOriginal;
                    if (currentEnlistedTransactionOriginal != null)
                    {
                        disposed = currentEnlistedTransactionOriginal.TransactionInformation == null;
                    }
                    else
                    {
                        disposed = false;
                    }

                    return disposed;
                }
                catch (ObjectDisposedException)
                {
                    return true;
                }
            }
        }

        protected internal bool IsConnectionDoomed { get; private set; }

        protected internal DbConnection Owner
        {
            get => _owningObject.TryGetTarget(out DbConnection connection) ? connection : null;
        }

        protected virtual bool ReadyToPrepareTransaction
        {
            get => true;
        }

        protected internal DbReferenceCollection ReferenceCollection { get; private set; }

        protected virtual bool UnbindOnTransactionCompletion
        {
            get => true;
        }

        #endregion

        #region Public/Internal Methods

        internal void ActivateConnection(Transaction transaction, TimeoutTimer timeout)
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.ActivateConnection|RES|INFO|CPOOL> {0}, Activating", ObjectID);

            Metrics.EnterActiveConnection();

            Activate(transaction, timeout);
        }

        internal void AddWeakReference(object value, int tag)
        {
            if (ReferenceCollection is null)
            {
                ReferenceCollection = CreateReferenceCollection();
                if (ReferenceCollection is null)
                {
                    throw ADP.InternalError(ADP.InternalErrorCode.CreateReferenceCollectionReturnedNull);
                }
            }

            ReferenceCollection.Add(value, tag);
        }

        public abstract DbTransaction BeginTransaction(System.Data.IsolationLevel il);

        public virtual void ChangeDatabase(string value)
        {
            throw ADP.MethodNotImplemented();
        }

        internal void CleanupConnectionOnTransactionCompletion(Transaction transaction)
        {
            DetachTransaction(transaction, false);

            In_DbConnectionPool pool = Pool;
            pool?.TransactionEnded(transaction, this);
        }

        internal virtual void CloseConnection(DbConnection owningObject, SqlConnectionFactory connectionFactory)
        {
            Debug.Assert(owningObject is not null, "null owningObject");
            Debug.Assert(connectionFactory is not null, "null connectionFactory");
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.CloseConnection|RES|CPOOL> {0} Closing.", ObjectID);

            if (connectionFactory.SetInnerConnectionFrom(owningObject, DbConnectionOpenBusy.SingletonInstance, this))
            {
                lock (this)
                {
                    bool lockToken = ObtainAdditionalLocksForClose();
                    try
                    {
                        PrepareForCloseConnection();

                        In_DbConnectionPool connectionPool = Pool;

                        DetachCurrentTransactionIfEnded();

                        if (connectionPool is not null)
                        {
                            connectionPool.ReturnInternalConnection(this, owningObject);

                        }
                        else
                        {
                            Deactivate();

                            Metrics.HardDisconnectRequest();

                            _owningObject.SetTarget(null);

                            if (IsTransactionRoot)
                            {
                                SetInStasis();
                            }
                            else
                            {
                                Metrics.ExitNonPooledConnection();
                                Dispose();
                            }
                        }
                    }
                    finally
                    {
                        ReleaseAdditionalLocksForClose(lockToken);

                        connectionFactory.SetInnerConnectionEvent(
                            owningObject,
                            DbConnectionClosedPreviouslyOpened.SingletonInstance);
                    }
                }
            }
        }

        internal void DeactivateConnection()
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.DeactivateConnection|RES|INFO|CPOOL> {0}, Deactivating", ObjectID);

            Metrics.ExitActiveConnection();

            if (!IsConnectionDoomed && Pool.UseLoadBalancing)
            {
                DateTime now = DateTime.UtcNow;
                if (now.Ticks - CreateTime.Ticks > Pool.LoadBalanceTimeout.Ticks)
                {
                    DoNotPoolThisConnection();
                }
            }
            Deactivate();
        }

        internal virtual void DelegatedTransactionEnded()
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.DelegatedTransactionEnded|RES|CPOOL> {0}, Delegated Transaction Completed.", ObjectID);

            if (_pooledCount == 1)
            {

                TerminateStasis(true);

                Deactivate();

                In_DbConnectionPool pool = Pool;

                if (pool == null)
                {
                    throw ADP.InternalError(ADP.InternalErrorCode.PooledObjectWithoutPool);
                }

                pool.PutObjectFromTransactedPool(this);
            }
            else if (_pooledCount == -1 && !_owningObject.TryGetTarget(out _))
            {
                TerminateStasis(false);
                Deactivate();

                Metrics.ExitNonPooledConnection();

                Dispose();
            }
        }

        internal void DetachCurrentTransactionIfEnded()
        {
            Transaction enlistedTransaction = EnlistedTransaction;
            if (enlistedTransaction != null)
            {
                bool transactionIsDead;
                try
                {
                    transactionIsDead = enlistedTransaction.TransactionInformation.Status != TransactionStatus.Active;
                }
                catch (TransactionException)
                {
                    transactionIsDead = true;
                }
                if (transactionIsDead)
                {
                    DetachTransaction(enlistedTransaction, true);
                }
            }
        }

        internal void DetachTransaction(Transaction transaction, bool isExplicitlyReleasing)
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.DetachTransaction|RES|CPOOL> {0}, Transaction Completed. (pooledCount={1})", ObjectID, _pooledCount);

            lock (transaction)
            {
                DbConnection owner = Owner;
                if (isExplicitlyReleasing || UnbindOnTransactionCompletion || owner is null)
                {
                    Transaction currentEnlistedTransaction = _enlistedTransaction;
                    if (currentEnlistedTransaction != null && transaction.Equals(currentEnlistedTransaction))
                    {
                        currentEnlistedTransaction.TransactionCompleted -= _transactionCompletedEventHandler;

                        EnlistedTransaction = null;

                        if (IsTxRootWaitingForTxEnd)
                        {
                            DelegatedTransactionEnded();
                        }
                    }
                }
            }
        }

        public virtual void Dispose()
        {
            Pool = null;
            IsConnectionDoomed = true;
            _enlistedTransactionOriginal = null;

            Transaction enlistedTransaction = Interlocked.Exchange(ref _enlistedTransaction, null);
            if (enlistedTransaction != null)
            {
                enlistedTransaction.Dispose();
            }
        }

        public abstract void EnlistTransaction(Transaction transaction);

        internal void MakeNonPooledObject(DbConnection owningObject)
        {
            Pool = null;
            _owningObject.SetTarget(owningObject);
            _pooledCount = -1;
        }

        internal void MakePooledConnection(In_DbConnectionPool connectionPool)
        {
            Pool = connectionPool;
        }

        internal void PostPop(DbConnection newOwner)
        {
            Debug.Assert(!IsEmancipated, "pooled object not in pool");

            if (_owningObject.TryGetTarget(out _))
            {
                throw ADP.InternalError(ADP.InternalErrorCode.PooledObjectHasOwner);
            }

            _owningObject.SetTarget(newOwner);
            _pooledCount--;

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.PostPop|RES|CPOOL> {0}, Preparing to pop from pool,  owning connection {1}, pooledCount={2}", ObjectID, 0, _pooledCount);

            if (Pool is not null)
            {
                if (_pooledCount != 0)
                {
                    throw ADP.InternalError(ADP.InternalErrorCode.PooledObjectInPoolMoreThanOnce);
                }
            }
            else if (_pooledCount != -1)
            {
                throw ADP.InternalError(ADP.InternalErrorCode.NonPooledObjectUsedMoreThanOnce);
            }
        }

        internal void SetReturnedTime()
        {
            SetReturnedTime(DateTime.UtcNow);
        }

        internal void SetReturnedTime(DateTime utcNow)
        {
            ReturnedTime = utcNow;
        }

        internal void PrePush(DbConnection expectedOwner)
        {
            bool isAlive = _owningObject.TryGetTarget(out DbConnection connection);
            if (expectedOwner is null)
            {
                if (isAlive)
                {
                    throw ADP.InternalError(ADP.InternalErrorCode.UnpooledObjectHasOwner);
                }
            }
            else if (isAlive && connection != expectedOwner)
            {
                throw ADP.InternalError(ADP.InternalErrorCode.UnpooledObjectHasWrongOwner);
            }
            if (_pooledCount != 0)
            {
                throw ADP.InternalError(ADP.InternalErrorCode.PushingObjectSecondTime);
            }

            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.PrePush|RES|CPOOL> {0}, Preparing to push into pool, owning connection {1}, pooledCount={2}", ObjectID, 0, _pooledCount);

            _pooledCount++;

            _owningObject.SetTarget(null);
        }

        internal void RemoveWeakReference(object value) =>
            ReferenceCollection?.Remove(value);

        internal abstract void ResetConnection();

        internal void SetInStasis()
        {
            IsTxRootWaitingForTxEnd = true;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.SetInStasis|RES|CPOOL> {0}, Non-Pooled Connection has Delegated Transaction, waiting to Dispose.", ObjectID);

            Metrics.EnterStasisConnection();
        }

        internal virtual bool TryOpenConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout)
        {
            throw ADP.ConnectionAlreadyOpen(State);
        }

        internal virtual bool TryReplaceConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout)
        {
            throw ADP.MethodNotImplemented();
        }

        #endregion

        #region Protected Methods

        protected abstract void Activate(Transaction transaction, TimeoutTimer timeout);

        protected virtual void CleanupTransactionOnCompletion(Transaction transaction)
        {
        }

        protected virtual DbReferenceCollection CreateReferenceCollection()
        {
            throw ADP.InternalError(ADP.InternalErrorCode.AttemptingToConstructReferenceCollectionOnStaticObject);
        }

        protected abstract void Deactivate();

        protected internal void DoNotPoolThisConnection()
        {
            _cannotBePooled = true;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.DoNotPoolThisConnection|RES|INFO|CPOOL> {0}, Marking pooled object as non-poolable so it will be disposed", ObjectID);
        }

        protected internal void DoomThisConnection()
        {
            IsConnectionDoomed = true;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.DoomThisConnection|RES|INFO|CPOOL> {0}, Dooming", ObjectID);
        }

        protected internal virtual DataTable GetSchema(
            SqlConnectionFactory factory,
            DbConnectionPoolGroup poolGroup,
            DbConnection outerConnection,
            string collectionName,
            string[] restrictions)
        {
            Debug.Assert(outerConnection is not null, "outerConnection may not be null.");

            SqlMetaDataFactory metaDataFactory = factory.GetMetaDataFactory(poolGroup, this);
            Debug.Assert(metaDataFactory is not null, "metaDataFactory may not be null.");

            return metaDataFactory.GetSchema(outerConnection, collectionName, restrictions);
        }

        protected internal virtual Task<DataTable> GetSchemaAsync(
            SqlConnectionFactory factory,
            DbConnectionPoolGroup poolGroup,
            DbConnection outerConnection,
            string collectionName,
            string[] restrictions,
            CancellationToken cancellationToken)
        {
            Debug.Assert(outerConnection is not null, "outerConnection may not be null.");

            SqlMetaDataFactory metaDataFactory = factory.GetMetaDataFactory(poolGroup, this);
            Debug.Assert(metaDataFactory is not null, "metaDataFactory may not be null.");

            return metaDataFactory.GetSchemaAsync(outerConnection, collectionName, restrictions, cancellationToken);
        }

        protected virtual bool ObtainAdditionalLocksForClose()
        {
            return false;
        }

        protected virtual void PrepareForCloseConnection()
        {
        }

        protected virtual void ReleaseAdditionalLocksForClose(bool lockToken)
        {
        }

        protected bool TryOpenConnectionInternal(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            bool forceNewConnection,
            TimeoutTimer timeout)
        {
            if (connectionFactory.SetInnerConnectionFrom(outerConnection, DbConnectionClosedConnecting.SingletonInstance, this))
            {
                DbConnectionInternal openConnection;
                try
                {
                    connectionFactory.PermissionDemand(outerConnection);
                    if (!connectionFactory.TryGetConnection(
                            outerConnection,
                            retry,
                            this,
                            timeout,
                            forceNewConnection,
                            out openConnection))
                    {
                        return false;
                    }
                }
                catch
                {
                    // This should occur for all exceptions, even ADP.UnCatchableExceptions.
                    connectionFactory.SetInnerConnectionTo(outerConnection, this);
                    throw;
                }

                if (openConnection == null)
                {
                    connectionFactory.SetInnerConnectionTo(outerConnection, this);
                    throw ADP.InternalConnectionError(ADP.ConnectionError.GetConnectionReturnsNull);
                }

                connectionFactory.SetInnerConnectionEvent(outerConnection, openConnection);
            }

            return true;
        }

        protected void UnDoomThisConnection()
        {
            IsConnectionDoomed = false;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.UnDoomThisConnection|RES|INFO|CPOOL> {0}, UnDooming", ObjectID);
        }

        #endregion

        #region Private Methods

        private void TerminateStasis(bool returningToPool)
        {
            string message = returningToPool
                ? "Delegated Transaction has ended, connection is closed.  Returning to general pool."
                : "Delegated Transaction has ended, connection is closed/leaked.  Disposing.";
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.TerminateStasis|RES|CPOOL> {0}, {1}", ObjectID, message);

            Metrics.ExitStasisConnection();

            IsTxRootWaitingForTxEnd = false;
        }

        private void TransactionCompletedEvent(object sender, TransactionEventArgs e)
        {
            Transaction transaction = e.Transaction;
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionInternal.TransactionCompletedEvent|RES|CPOOL> {0}, Transaction Completed. (pooledCount = {1})", ObjectID, _pooledCount);

            CleanupTransactionOnCompletion(transaction);
            CleanupConnectionOnTransactionCompletion(transaction);
        }

#if NETFRAMEWORK
        // TODO: Review whether we need the unmanaged code permission when we have the new object model available.
        [SecurityPermission(SecurityAction.Assert, Flags = SecurityPermissionFlag.UnmanagedCode)]
#endif
        private void TransactionOutcomeEnlist(Transaction transaction)
        {
            _transactionCompletedEventHandler ??= TransactionCompletedEvent;
            transaction.TransactionCompleted += _transactionCompletedEventHandler;
        }

        #endregion
    }
}
