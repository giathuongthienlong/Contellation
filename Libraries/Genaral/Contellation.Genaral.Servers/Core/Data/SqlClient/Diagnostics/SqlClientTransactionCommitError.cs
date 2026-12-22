using System.Collections;
using System.Data;

namespace Core.Data.SqlClient.Diagnostics
{
    public sealed class SqlClientTransactionCommitError : IReadOnlyList<KeyValuePair<string, object>>
    {
        public const string Name = "Core.Data.SqlClient.WriteTransactionCommitError";

        internal SqlClientTransactionCommitError(
            Guid operationId,
            string operation,
            long timestamp,
            IsolationLevel isolationLevel,
            SqlConnection connection,
            long? transactionId,
            Exception ex)
        {
            OperationId = operationId;
            Operation = operation;
            Timestamp = timestamp;
            IsolationLevel = isolationLevel;
            Connection = connection;
            TransactionId = transactionId;
            Exception = ex;
        }

        public Guid OperationId { get; }
        public string Operation { get; }
        public long Timestamp { get; }

        public IsolationLevel IsolationLevel { get; }
        public SqlConnection Connection { get; }
        public long? TransactionId { get; }
        public Exception Exception { get; }

        public int Count => 3 + 4;

        public KeyValuePair<string, object> this[int index]
        {
            get => index switch
            {
                0 => new KeyValuePair<string, object>(nameof(OperationId), OperationId),
                1 => new KeyValuePair<string, object>(nameof(Operation), Operation),
                2 => new KeyValuePair<string, object>(nameof(Timestamp), Timestamp),
                3 => new KeyValuePair<string, object>(nameof(IsolationLevel), IsolationLevel),
                4 => new KeyValuePair<string, object>(nameof(Connection), Connection),
                5 => new KeyValuePair<string, object>(nameof(TransactionId), TransactionId),
                6 => new KeyValuePair<string, object>(nameof(Exception), Exception),
                _ => throw new IndexOutOfRangeException(nameof(index)),
            };
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
        {
            int count = Count;
            for (int index = 0; index < count; index++)
            {
                yield return this[index];
            }
        }
    }
}
