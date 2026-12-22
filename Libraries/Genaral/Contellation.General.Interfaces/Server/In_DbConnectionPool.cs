using Core.Data.ProviderBase;
using Core.Data.SqlClient;
using Core.Data.SqlClient.ConnectionPool;
using System.Collections.Concurrent;
using System.Data.Common;
using System.Transactions;

namespace Contellation.General.Interfaces.Server
{
    internal interface In_DbConnectionPool
    {
        #region Properties
        ConcurrentDictionary<DbConnectionPoolAuthenticationContextKey, DbConnectionPoolAuthenticationContext> AuthenticationContexts { get; }

        SqlConnectionFactory ConnectionFactory { get; }

        In_SqlClientMetrics Metrics { get; }

        int Count { get; }

        int IdleCount { get; }

        bool ErrorOccurred { get; }

        int Id { get; }

        DbConnectionPoolIdentity Identity { get; }

        bool IsRunning { get; }

        TimeSpan LoadBalanceTimeout { get; }

        DbConnectionPoolGroup PoolGroup { get; }

        DbConnectionPoolGroupOptions PoolGroupOptions { get; }

        DbConnectionPoolProviderInfo ProviderInfo { get; }

        TransactedConnectionPool TransactedConnectionPool { get; }

        bool UseLoadBalancing { get; }
        #endregion

        #region Methods
        void Clear();

        bool TryGetConnection(DbConnection owningObject, TaskCompletionSource<DbConnectionInternal>? taskCompletionSource, TimeoutTimer timeout, out DbConnectionInternal? connection);

        DbConnectionInternal? ReplaceConnection(DbConnection owningObject, DbConnectionInternal oldConnection, TimeoutTimer timeout);

        void ReturnInternalConnection(DbConnectionInternal obj, DbConnection? owningObject);

        void PutObjectFromTransactedPool(DbConnectionInternal obj);

        void Startup();

        void Shutdown();

        bool TryPrune();

        void TransactionEnded(Transaction transaction, DbConnectionInternal transactedObject);
        #endregion
    }
}
