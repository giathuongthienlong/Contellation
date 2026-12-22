using Core.Data.Common;
using Core.Data.SqlClient;
using Core.Data.SqlClient.ConnectionPool;
using System.Data;
using System.Data.Common;
using System.Diagnostics;

namespace Core.Data.ProviderBase
{
    internal abstract class DbConnectionClosed : DbConnectionInternal
    {
        protected DbConnectionClosed(ConnectionState state, bool hidePassword, bool allowSetConnectionString) : base(state, hidePassword, allowSetConnectionString)
        {
        }

        public override string ServerVersion => throw ADP.ClosedConnectionError();

        public override ConnectionCapabilities Capabilities => throw ADP.ClosedConnectionError();

        protected override void Activate(System.Transactions.Transaction transaction, TimeoutTimer timeout) => throw ADP.ClosedConnectionError();

        public override DbTransaction BeginTransaction(IsolationLevel il) => throw ADP.ClosedConnectionError();

        public override void ChangeDatabase(string database) => throw ADP.ClosedConnectionError();

        internal override void CloseConnection(DbConnection owningObject, SqlConnectionFactory connectionFactory)
        {
        }

        protected override void Deactivate() => ADP.ClosedConnectionError();

        public override void EnlistTransaction(System.Transactions.Transaction transaction) => throw ADP.ClosedConnectionError();

        protected internal override DataTable GetSchema(
            SqlConnectionFactory factory,
            DbConnectionPoolGroup poolGroup,
            DbConnection outerConnection,
            string collectionName,
            string[] restrictions)
        {
            throw ADP.ClosedConnectionError();
        }

        protected internal override Task<DataTable> GetSchemaAsync(
            SqlConnectionFactory factory,
            DbConnectionPoolGroup poolGroup,
            DbConnection outerConnection,
            string collectionName,
            string[] restrictions,
            CancellationToken cancellationToken)
            => throw ADP.ClosedConnectionError();

        protected override DbReferenceCollection CreateReferenceCollection() => throw ADP.ClosedConnectionError();

        internal override bool TryOpenConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout) =>
            TryOpenConnectionInternal(outerConnection, connectionFactory, retry, forceNewConnection: false, timeout);

        /// <inheritdoc/>
        internal override void ResetConnection() => throw ADP.ClosedConnectionError();
    }

    internal abstract class DbConnectionBusy : DbConnectionClosed
    {
        protected DbConnectionBusy(ConnectionState state) : base(state, true, false)
        {
        }

        internal override bool TryOpenConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout)
            => throw ADP.ConnectionAlreadyOpen(State);
    }

    internal sealed class DbConnectionClosedBusy : DbConnectionBusy
    {
        internal static readonly DbConnectionInternal SingletonInstance = new DbConnectionClosedBusy();   // singleton object

        private DbConnectionClosedBusy() : base(ConnectionState.Closed)
        {
        }
    }

    internal sealed class DbConnectionOpenBusy : DbConnectionBusy
    {
        internal static readonly DbConnectionInternal SingletonInstance = new DbConnectionOpenBusy();   // singleton object

        private DbConnectionOpenBusy() : base(ConnectionState.Open)
        {
        }
    }

    internal sealed class DbConnectionClosedConnecting : DbConnectionBusy
    {
        internal static readonly DbConnectionInternal SingletonInstance = new DbConnectionClosedConnecting();   // singleton object

        private DbConnectionClosedConnecting() : base(ConnectionState.Connecting)
        {
        }

        internal override void CloseConnection(DbConnection owningObject, SqlConnectionFactory connectionFactory)
        {
            connectionFactory.SetInnerConnectionTo(owningObject, DbConnectionClosedPreviouslyOpened.SingletonInstance);
        }

        internal override bool TryReplaceConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout) =>
            TryOpenConnection(outerConnection, connectionFactory, retry, timeout);

        internal override bool TryOpenConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout)
        {
            if (retry == null || !retry.Task.IsCompleted)
            {

                throw ADP.ConnectionAlreadyOpen(State);
            }

            Debug.Assert(retry.Task.Status == TaskStatus.RanToCompletion, "retry task must be completed successfully");
            DbConnectionInternal openConnection = retry.Task.Result;
            if (openConnection == null)
            {
                connectionFactory.SetInnerConnectionTo(outerConnection, this);
                throw ADP.InternalConnectionError(ADP.ConnectionError.GetConnectionReturnsNull);
            }
            connectionFactory.SetInnerConnectionEvent(outerConnection, openConnection);

            return true;
        }
    }

    internal sealed class DbConnectionClosedNeverOpened : DbConnectionClosed
    {
        internal static readonly DbConnectionInternal SingletonInstance = new DbConnectionClosedNeverOpened();   // singleton object

        private DbConnectionClosedNeverOpened() : base(ConnectionState.Closed, false, true)
        {
        }
    }

    internal sealed class DbConnectionClosedPreviouslyOpened : DbConnectionClosed
    {
        internal static readonly DbConnectionInternal SingletonInstance = new DbConnectionClosedPreviouslyOpened();   // singleton object

        private DbConnectionClosedPreviouslyOpened() : base(ConnectionState.Closed, true, true)
        {
        }

        internal override bool TryReplaceConnection(
            DbConnection outerConnection,
            SqlConnectionFactory connectionFactory,
            TaskCompletionSource<DbConnectionInternal> retry,
            TimeoutTimer timeout) =>
            TryOpenConnection(outerConnection, connectionFactory, retry, timeout);
    }
}
