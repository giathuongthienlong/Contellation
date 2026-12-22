using Core.Data.SqlClient;

namespace Contellation.Genaral.Structs.Servers
{
    internal readonly ref struct ValueSqlStatisticsScope : IDisposable
    {
        private readonly SqlStatistics _statistics;

        public ValueSqlStatisticsScope(SqlStatistics statistics) => _statistics = SqlStatistics.StartTimer(statistics);

        public void Dispose() => SqlStatistics.StopTimer(_statistics);
    }
}
