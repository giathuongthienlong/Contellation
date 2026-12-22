using System.Collections;

namespace Core.Data.SqlClient.Diagnostics
{
    public sealed class SqlClientConnectionOpenBefore : IReadOnlyList<KeyValuePair<string, object>>
    {
        public const string Name = "Core.Data.SqlClient.WriteConnectionOpenBefore";

        internal SqlClientConnectionOpenBefore(
            Guid operationId,
            string operation,
            long timestamp,
            SqlConnection connection,
            string clientVersion)
        {
            OperationId = operationId;
            Operation = operation;
            Timestamp = timestamp;
            Connection = connection;
            ClientVersion = clientVersion;
        }

        public Guid OperationId { get; }
        public string Operation { get; }
        public long Timestamp { get; }
        public SqlConnection Connection { get; }
        public string ClientVersion { get; }

        public int Count => 3 + 2;

        public KeyValuePair<string, object> this[int index]
        {
            get => index switch
            {
                0 => new KeyValuePair<string, object>(nameof(OperationId), OperationId),
                1 => new KeyValuePair<string, object>(nameof(Operation), Operation),
                2 => new KeyValuePair<string, object>(nameof(Timestamp), Timestamp),
                3 => new KeyValuePair<string, object>(nameof(Connection), Connection),
                4 => new KeyValuePair<string, object>(nameof(ClientVersion), ClientVersion),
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
