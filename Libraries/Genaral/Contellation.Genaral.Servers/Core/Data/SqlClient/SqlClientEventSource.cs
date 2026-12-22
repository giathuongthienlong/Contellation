using Contellation.General.Event.Server;
using Core.Data.SqlClient.Diagnostics;

namespace Core.Data.SqlClient
{
    internal static class SqlClientDiagnostics
    {
        private static bool s_initialMetricsEnabled = false;

        public static readonly SqlClientMetrics Metrics;

        static SqlClientDiagnostics()
        {
            SqlClientEventSource.OnEventSourceEnabled = () =>
            {
                if (Metrics is null)
                {
                    s_initialMetricsEnabled = true;
                }
                else
                {
#if NET
                    Metrics.EnableEventCounters();
#endif
                }
            };

            Metrics = new SqlClientMetrics(
                SqlClientEventSource.Log,
                SqlClientEventSource.WasEnabled || s_initialMetricsEnabled);
        }
    }
}
