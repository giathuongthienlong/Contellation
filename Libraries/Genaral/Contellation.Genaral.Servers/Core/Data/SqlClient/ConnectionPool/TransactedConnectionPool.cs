using Contellation.General.Interfaces.Server;
using Core.Data.ProviderBase;
using System.Diagnostics;
using System.Transactions;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal class TransactedConnectionPool
    {
        internal sealed class TransactedConnectionList : List<DbConnectionInternal>
        {
            private readonly Transaction _transaction;

            internal TransactedConnectionList(int initialAllocation, Transaction tx) : base(initialAllocation)
            {
                _transaction = tx;
            }

            internal void Dispose()
            {
                if (_transaction != null)
                {
                    _transaction.Dispose();
                }
            }
        }

        #region Fields
        private static int _objectTypeCount;
        internal readonly int _objectID = System.Threading.Interlocked.Increment(ref _objectTypeCount);
        private readonly In_SqlClientMetrics _metrics;

        #endregion

        internal TransactedConnectionPool(In_DbConnectionPool pool, In_SqlClientMetrics metrics)
        {
            Pool = pool;
            _metrics = metrics;
            TransactedConnections = new Dictionary<Transaction, TransactedConnectionList>();
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.TransactedConnectionPool|RES|CPOOL> {0}, Constructed for connection pool {1}", Id, Pool.Id);
        }

        #region Properties

        internal int Id => _objectID;

        internal In_DbConnectionPool Pool { get; }

        internal Dictionary<Transaction, TransactedConnectionList> TransactedConnections { get; }

        #endregion

        #region Methods

        internal DbConnectionInternal? GetTransactedObject(Transaction transaction)
        {
            DbConnectionInternal? transactedObject = null;

            TransactedConnectionList? connections;
            bool txnFound = false;

            lock (TransactedConnections)
            {
                txnFound = TransactedConnections.TryGetValue(transaction, out connections);
            }

            if (txnFound && connections is not null)
            {
                lock (connections)
                {
                    int i = connections.Count - 1;
                    if (0 <= i)
                    {
                        transactedObject = connections[i];
                        connections.RemoveAt(i);
                    }
                }
            }

            if (transactedObject != null)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.GetTransactedObject|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Popped.", Id, transaction.GetHashCode(), transactedObject.ObjectID);
            }
            return transactedObject;
        }

        internal void PutTransactedObject(Transaction transaction, DbConnectionInternal transactedObject)
        {
            TransactedConnectionList? connections;
            bool txnFound = false;


            lock (TransactedConnections)
            {
                if ((txnFound = TransactedConnections.TryGetValue(transaction, out connections))
                    && connections is not null)
                {
                    lock (connections)
                    {
                        SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.PutTransactedObject|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Pushing.", Id, transaction.GetHashCode(), transactedObject.ObjectID);
                        connections.Add(transactedObject);
                    }
                }
            }

            if (!txnFound)
            {
                Transaction? transactionClone = null;
                TransactedConnectionList? newConnections = null;

                try
                {
                    transactionClone = transaction.Clone();
                    newConnections = new TransactedConnectionList(2, transactionClone);

                    lock (TransactedConnections)
                    {
                        if (TransactedConnections.TryGetValue(transaction, out connections)
                            && connections is not null)
                        {
                            lock (connections)
                            {
                                Debug.Assert(0 > connections.IndexOf(transactedObject), "adding to pool a second time?");
                                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.PutTransactedObject|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Pushing.", Id, transaction.GetHashCode(), transactedObject.ObjectID);
                                connections.Add(transactedObject);
                            }
                        }
                        else
                        {
                            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.PutTransactedObject|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Adding List to transacted pool.", Id, transaction.GetHashCode(), transactedObject.ObjectID);

                            // add the connection/transacted object to the list
                            newConnections.Add(transactedObject);

                            TransactedConnections.Add(transactionClone, newConnections);
                            transactionClone = null;
                        }
                    }
                }
                finally
                {
                    if (transactionClone != null)
                    {
                        if (newConnections != null)
                        {
                            newConnections.Dispose();
                        }
                        else
                        {
                            transactionClone.Dispose();
                        }
                    }
                }
                SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.PutTransactedObject|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Added.", Id, transaction.GetHashCode(), transactedObject.ObjectID);
            }

            _metrics.EnterFreeConnection();
        }

        internal void TransactionEnded(Transaction transaction, DbConnectionInternal transactedObject)
        {
            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.TransactionEnded|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Transaction Completed", Id, transaction.GetHashCode(), transactedObject.ObjectID);
            TransactedConnectionList? connections;
            int entry = -1;


            lock (TransactedConnections)
            {
                if (TransactedConnections.TryGetValue(transaction, out connections)
                    && connections is not null)
                {
                    bool shouldDisposeConnections = false;

                    lock (connections)
                    {
                        entry = connections.IndexOf(transactedObject);

                        if (entry >= 0)
                        {
                            connections.RemoveAt(entry);
                        }

                        if (0 >= connections.Count)
                        {
                            SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.TransactionEnded|RES|CPOOL> {0}, Transaction {1}, Removing List from transacted pool.", Id, transaction.GetHashCode());
                            TransactedConnections.Remove(transaction);

                            shouldDisposeConnections = true;
                        }
                    }

                    if (shouldDisposeConnections)
                    {
                        connections.Dispose();
                    }
                }
                else
                {
                    SqlClientEventSource.Log.TryPoolerTraceEvent("<prov.DbConnectionPool.TransactedConnectionPool.TransactionEnded|RES|CPOOL> {0}, Transaction {1}, Connection {2}, Transacted pool not yet created prior to transaction completing. Connection may be leaked.", Id, transaction.GetHashCode(), transactedObject.ObjectID);
                }
            }

            if (0 <= entry)
            {
                _metrics.ExitFreeConnection();
                Pool.PutObjectFromTransactedPool(transactedObject);
            }
        }

        #endregion
    }
}
