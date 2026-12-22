using Contellation.Genaral.Enums.Server;
using Contellation.Genaral.Structs.Servers.Diagnostics;
using Contellation.General.Event.Server;
using Contellation.General.Exceptions.Server;
using Core.Data.Common;
using Core.Data.SqlClient.Connection;
using Core.Data.SqlClient.Diagnostics;
using Core.Data.SqlClient.Parser;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Diagnostics;

namespace Core.Data.SqlClient
{
    public sealed class SqlTransaction : DbTransaction
    {
        private static readonly SqlDiagnosticListener s_diagnosticListener = new();

        private static int s_objectTypeCount;

        private readonly SqlConnection _connection;
        private readonly IsolationLevel _isolationLevel;
        private bool _isFromApi;

        internal SqlTransaction(
            SqlConnectionInternal internalConnection,
            SqlConnection con,
            IsolationLevel iso,
            SqlInternalTransaction internalTransaction)
        {
#if NETFRAMEWORK
            SqlConnection.VerifyExecutePermission();
#endif
            _isolationLevel = iso;
            _connection = con;

            if (internalTransaction == null)
            {
                InternalTransaction = new SqlInternalTransaction(
                    internalConnection,
                    TransactionType.LocalFromAPI,
                    this);
            }
            else
            {
                Debug.Assert(internalConnection.CurrentTransaction == internalTransaction,
                    "Unexpected Parser.CurrentTransaction state!");
                InternalTransaction = internalTransaction;
                InternalTransaction.InitParent(this);
            }
        }

        #region Properties

        public new SqlConnection Connection => IsZombied ? null : _connection;

        public override IsolationLevel IsolationLevel
        {
            get
            {
                ZombieCheck();
                return _isolationLevel;
            }
        }

        internal SqlInternalTransaction InternalTransaction { get; private set; }

        internal bool IsZombied => InternalTransaction == null || InternalTransaction.IsCompleted;

        internal int ObjectId { get; } = Interlocked.Increment(ref s_objectTypeCount);

        protected override DbConnection DbConnection => Connection;

        private bool IsPartialZombie => InternalTransaction?.IsCompleted == true;

        private SqlStatistics Statistics => _connection?.StatisticsEnabled == true ? _connection.Statistics : null;

        #endregion

        public override void Commit()
        {
            using DiagnosticTransactionScope diagnosticScope = s_diagnosticListener.CreateTransactionCommitScope(
                _isolationLevel,
                _connection,
                InternalTransaction);

            ZombieCheck();

            using (SqlClientEventScope.Create("SqlTransaction.Commit | API | Object Id {0}", ObjectId))
            {
                SqlStatistics statistics = null;

                SqlClientEventSource.Log.TryCorrelationTraceEvent(
                    "SqlTransaction.Commit | API | Correlation | Object Id {0}, Activity Id {1}, Client Connection Id {2}",
                    ObjectId,
                    ActivityCorrelator.Current,
                    Connection?.ClientConnectionId);

                try
                {
                    statistics = SqlStatistics.StartTimer(Statistics);

                    _isFromApi = true;

                    InternalTransaction.Commit();
                }

                catch (SqlException ex)
                {
                    diagnosticScope.SetException(ex);

                    if (ex.InnerException is Win32Exception innerException && innerException.NativeErrorCode == TdsEnums.SNI_WAIT_TIMEOUT)
                    {
                        _connection.Abort(ex);
                    }
                    throw;
                }
                catch (Exception ex)
                {
                    diagnosticScope.SetException(ex);
                    throw;
                }
                finally
                {
                    SqlStatistics.StopTimer(statistics);
                    _isFromApi = false;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (!IsZombied && !IsPartialZombie)
                {
                    InternalTransaction.Dispose();
                }
            }

            base.Dispose(disposing);
        }

        public override void Rollback()
        {
            using DiagnosticTransactionScope diagnosticScope = s_diagnosticListener.CreateTransactionRollbackScope(
                _isolationLevel,
                _connection,
                InternalTransaction,
                transactionName: null);

            if (IsPartialZombie)
            {
                SqlClientEventSource.Log.TryAdvancedTraceEvent(
                    "SqlTransaction.Rollback | ADV | Object Id {0}, partial zombie no rollback required",
                    ObjectId);

                InternalTransaction = null; 
            }
            else
            {
                ZombieCheck();

                SqlStatistics statistics = null;
                using (SqlClientEventScope.Create("SqlTransaction.Rollback | API | Object Id {0}", ObjectId))
                {
                    SqlClientEventSource.Log.TryCorrelationTraceEvent(
                        "SqlTransaction.Rollback | API | Correlation | Object Id {0}, ActivityID {1}, Client Connection Id {2}",
                        ObjectId,
                        ActivityCorrelator.Current,
                        Connection?.ClientConnectionId);

                    try
                    {

                        statistics = SqlStatistics.StartTimer(Statistics);

                        _isFromApi = true;
                        InternalTransaction.Rollback();
                    }
                    catch (Exception ex)
                    {
                        diagnosticScope.SetException(ex);
                        throw;
                    }
                    finally
                    {
                        SqlStatistics.StopTimer(statistics);
                        _isFromApi = false;
                    }
                }
            }
        }

#if NET
        public override void Rollback(string transactionName)
#else
        public void Rollback(string transactionName)
#endif
        {
            using DiagnosticTransactionScope diagnosticScope = s_diagnosticListener.CreateTransactionRollbackScope(
                _isolationLevel,
                _connection,
                InternalTransaction,
                transactionName);

#if NETFRAMEWORK
            SqlConnection.ExecutePermission.Demand(); // MDAC 81476
#endif

            ZombieCheck();

            var eventScopeEnter = SqlClientEventScope.Create(SqlClientEventSource.Log.TryScopeEnterEvent(
                "SqlTransaction.Rollback | API | Object Id {0}, Transaction Name='{1}', ActivityID {2}, Client Connection Id {3}",
                ObjectId,
                transactionName,
                ActivityCorrelator.Current,
                Connection?.ClientConnectionId));
            using (eventScopeEnter)
            {
                SqlStatistics statistics = null;
                try
                {
                    statistics = SqlStatistics.StartTimer(Statistics);

                    _isFromApi = true;
                    InternalTransaction.Rollback(transactionName);
                }
                catch (Exception ex)
                {
                    diagnosticScope.SetException(ex);
                    throw;
                }
                finally
                {
                    SqlStatistics.StopTimer(statistics);
                    _isFromApi = false;
                }
            }
        }

#if NET
        public override void Save(string savePointName)
#else
        public void Save(string savePointName)
#endif
        {
#if NETFRAMEWORK
            SqlConnection.ExecutePermission.Demand(); // MDAC 81476
#endif

            ZombieCheck();

            SqlStatistics statistics = null;
            using (SqlClientEventScope.Create("SqlTransaction.Save | API | Object Id {0} | Save Point Name '{1}'", ObjectId, savePointName))
            {
                try
                {
                    statistics = SqlStatistics.StartTimer(Statistics);

                    InternalTransaction.Save(savePointName);
                }
                finally
                {
                    SqlStatistics.StopTimer(statistics);
                }
            }
        }

        internal void Zombie()
        {
            if (_connection.InnerConnection is SqlConnectionInternal && !_isFromApi)
            {
                SqlClientEventSource.Log.TryAdvancedTraceEvent(
                    "SqlTransaction.Zombie | ADV | Object Id {0} yukon deferred zombie",
                    ObjectId);
            }
            else
            {
                InternalTransaction = null;
            }
        }

        private void ZombieCheck()
        {
            if (IsZombied)
            {
                if (IsPartialZombie)
                {
                    InternalTransaction = null;
                }

                throw ADP.TransactionZombied(this);
            }
        }
    }
}
