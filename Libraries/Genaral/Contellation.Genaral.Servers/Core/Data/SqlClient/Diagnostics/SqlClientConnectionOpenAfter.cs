using System.Collections;

namespace Core.Data.SqlClient.Diagnostics
{
    public sealed class SqlClientConnectionOpenAfter : IReadOnlyList<KeyValuePair<string, object>>
    {
        public const string Name = "Core.Data.SqlClient.WriteConnectionOpenAfter";

        internal SqlClientConnectionOpenAfter(
            Guid operationId,
            string operation,
            long timestamp,
            Guid connectionId,
            SqlConnection connection,
            string clientVersion,
            IDictionary statistics)
        {
            OperationId = operationId;
            Operation = operation;
            Timestamp = timestamp;
            ConnectionId = connectionId;
            Connection = connection;
            ClientVersion = clientVersion;
            Statistics = statistics;
        }

        public Guid OperationId { get; }
        public string Operation { get; }
        public long Timestamp { get; }
        public Guid ConnectionId { get; }
        public SqlConnection Connection { get; }
        public string ClientVersion { get; }
        public IDictionary Statistics { get; }

        public int Count => 3 + 4;

        public KeyValuePair<string, object> this[int index]
        {
            get => index switch
            {
                0 => new KeyValuePair<string, object>(nameof(OperationId), OperationId),
                1 => new KeyValuePair<string, object>(nameof(Operation), Operation),
                2 => new KeyValuePair<string, object>(nameof(Timestamp), Timestamp),
                3 => new KeyValuePair<string, object>(nameof(ConnectionId), ConnectionId),
                4 => new KeyValuePair<string, object>(nameof(Connection), Connection),
                5 => new KeyValuePair<string, object>(nameof(ClientVersion), ClientVersion),
                6 => new KeyValuePair<string, object>(nameof(Statistics), Statistics),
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
