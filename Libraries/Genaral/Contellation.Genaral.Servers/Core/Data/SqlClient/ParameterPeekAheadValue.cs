using Core.Data.SqlClient.Server;

namespace Core.Data.SqlClient
{
    internal class ParameterPeekAheadValue
    {
        // Peekahead for IEnumerable<SqlDataRecord>
        internal IEnumerator<SqlDataRecord> Enumerator;
        internal SqlDataRecord FirstRecord;
    }
}
