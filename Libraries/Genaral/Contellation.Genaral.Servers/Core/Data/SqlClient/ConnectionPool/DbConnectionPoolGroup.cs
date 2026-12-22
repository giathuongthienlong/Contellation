using Contellation.Genaral.Enums.Server;
using Contellation.General.Interfaces.Server;
using Core.Data.Common;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{

    internal sealed class DbConnectionPoolGroup
    {
        private readonly SqlConnectionOptions _connectionOptions;
        private readonly ConnectionPoolKey _poolKey;
        private readonly DbConnectionPoolGroupOptions _poolGroupOptions;
        private ConcurrentDictionary<DbConnectionPoolIdentity, In_DbConnectionPool> _poolCollection;

        private int _state;

        private DbConnectionPoolGroupProviderInfo _providerInfo;

        private static int s_objectTypeCount;

        private const int PoolGroupStateActive = 1; 
        private const int PoolGroupStateIdle = 2; 
        private const int PoolGroupStateDisabled = 4;

        internal DbConnectionPoolGroup(SqlConnectionOptions connectionOptions, ConnectionPoolKey key, DbConnectionPoolGroupOptions poolGroupOptions)
        {
            Debug.Assert(connectionOptions != null, "null connection options");

            _connectionOptions = connectionOptions;
            _poolKey = key;
            _poolGroupOptions = poolGroupOptions;

            _poolCollection = new ConcurrentDictionary<DbConnectionPoolIdentity, In_DbConnectionPool>();
            _state = PoolGroupStateActive;
        }

        internal SqlConnectionOptions ConnectionOptions => _connectionOptions;

        internal ConnectionPoolKey PoolKey => _poolKey;

        internal DbConnectionPoolGroupProviderInfo ProviderInfo
        {
            get
            {
                return _providerInfo;
            }
            set
            {
                _providerInfo = value;
                if (value != null)
                {
                    _providerInfo.PoolGroup = this;
                }
            }
        }

        internal bool IsDisabled => (PoolGroupStateDisabled == _state);

        internal int ObjectID { get; } = Interlocked.Increment(ref s_objectTypeCount);

        internal DbConnectionPoolGroupOptions PoolGroupOptions => _poolGroupOptions;

        internal SqlMetaDataFactory MetaDataFactory { get; set; }

        internal bool IsBlockingPeriodEnabled()
        {
            return _connectionOptions.PoolBlockingPeriod switch
            {
                PoolBlockingPeriod.Auto => !ADP.IsAzureSqlServerEndpoint(_connectionOptions.DataSource),
                PoolBlockingPeriod.AlwaysBlock => true,
                PoolBlockingPeriod.NeverBlock => false,
                _ => true
            };
        }

        internal int Clear()
        {
            ConcurrentDictionary<DbConnectionPoolIdentity, In_DbConnectionPool> oldPoolCollection = null;
            lock (this)
            {
                if (_poolCollection.Count > 0)
                {
                    oldPoolCollection = _poolCollection;
                    _poolCollection = new ConcurrentDictionary<DbConnectionPoolIdentity, In_DbConnectionPool>();
                }
            }

            if (oldPoolCollection != null)
            {
                foreach (KeyValuePair<DbConnectionPoolIdentity, In_DbConnectionPool> entry in oldPoolCollection)
                {
                    In_DbConnectionPool pool = entry.Value;
                    if (pool != null)
                    {
                        SqlConnectionFactory connectionFactory = pool.ConnectionFactory;

                        connectionFactory.QueuePoolForRelease(pool, true);
                    }
                }
            }

            return _poolCollection.Count;
        }

        internal In_DbConnectionPool GetConnectionPool(SqlConnectionFactory connectionFactory)
        {
            In_DbConnectionPool pool = null;
            if (_poolGroupOptions != null)
            {
                DbConnectionPoolIdentity currentIdentity = DbConnectionPoolIdentity.NoIdentity;

                if (_poolGroupOptions.PoolByIdentity)
                {

                    currentIdentity = DbConnectionPoolIdentity.GetCurrent();

                    if (currentIdentity.IsRestricted)
                    {
                        currentIdentity = null;
                    }
                }

                if (currentIdentity != null)
                {
                    if (!_poolCollection.TryGetValue(currentIdentity, out pool))
                    {
                        lock (this)
                        {
                            if (!_poolCollection.TryGetValue(currentIdentity, out pool))
                            {
                                DbConnectionPoolProviderInfo connectionPoolProviderInfo = connectionFactory.CreateConnectionPoolProviderInfo(ConnectionOptions);

                                In_DbConnectionPool newPool;
                                if (LocalAppContextSwitches.UseConnectionPoolV2)
                                {
                                    newPool = new ChannelDbConnectionPool(connectionFactory, this, currentIdentity, connectionPoolProviderInfo);
                                }
                                else
                                {
                                    newPool = new WaitHandleDbConnectionPool(connectionFactory, this, currentIdentity, connectionPoolProviderInfo);
                                }

                                if (MarkPoolGroupAsActive())
                                {
                                    bool addResult = _poolCollection.TryAdd(currentIdentity, newPool);
                                    Debug.Assert(addResult, "No other pool with current identity should exist at this point");
                                    SqlClientDiagnostics.Metrics.EnterActiveConnectionPool();
                                    pool = newPool;
                                }
                                else
                                {
                                    Debug.Assert(PoolGroupStateDisabled == _state, "state should be disabled");
                                    newPool.Shutdown();
                                }
                            }
                            else
                            {
                                Debug.Assert(PoolGroupStateActive == _state, "state should be active since a pool exists and lock holds");
                            }
                        }
                    }
                }
            }

            if (pool == null)
            {
                lock (this)
                {
                    MarkPoolGroupAsActive();
                }
            }
            return pool;
        }

        private bool MarkPoolGroupAsActive()
        {

            if (PoolGroupStateIdle == _state)
            {
                _state = PoolGroupStateActive;
                SqlClientEventSource.Log.TryTraceEvent("<prov.DbConnectionPoolGroup.ClearInternal|RES|INFO|CPOOL> {0}, Active", ObjectID);
            }
            return (PoolGroupStateActive == _state);
        }

        internal bool Prune()
        {
            // must only call from DbConnectionFactory.PruneConnectionPoolGroups on background timer thread
            // must lock(DbConnectionFactory._connectionPoolGroups.SyncRoot) before calling ReadyToRemove
            //     to avoid conflict with DbConnectionFactory.CreateConnectionPoolGroup replacing pool entry
            lock (this)
            {
                if (_poolCollection.Count > 0)
                {
                    var newPoolCollection = new ConcurrentDictionary<DbConnectionPoolIdentity, In_DbConnectionPool>();

                    foreach (KeyValuePair<DbConnectionPoolIdentity, In_DbConnectionPool> entry in _poolCollection)
                    {
                        In_DbConnectionPool pool = entry.Value;
                        if (pool != null)
                        {
                            if (pool.TryPrune())
                            {
                                SqlConnectionFactory connectionFactory = pool.ConnectionFactory;

                                connectionFactory.QueuePoolForRelease(pool, false);
                            }
                            else
                            {
                                newPoolCollection.TryAdd(entry.Key, entry.Value);
                            }
                        }
                    }
                    _poolCollection = newPoolCollection;
                }

                if (0 == _poolCollection.Count)
                {
                    if (PoolGroupStateActive == _state)
                    {
                        _state = PoolGroupStateIdle;
                        SqlClientEventSource.Log.TryTraceEvent("<prov.DbConnectionPoolGroup.ClearInternal|RES|INFO|CPOOL> {0}, Idle", ObjectID);
                    }
                    else if (PoolGroupStateIdle == _state)
                    {
                        _state = PoolGroupStateDisabled;
                        SqlClientEventSource.Log.TryTraceEvent("<prov.DbConnectionPoolGroup.ReadyToRemove|RES|INFO|CPOOL> {0}, Disabled", ObjectID);
                    }
                }
                return (PoolGroupStateDisabled == _state);
            }
        }
    }
}
