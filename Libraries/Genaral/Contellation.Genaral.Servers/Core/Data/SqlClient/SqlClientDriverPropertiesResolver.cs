using Contellation.Genaral.Enums.Server.SqlClient;

namespace Core.Data.SqlClient
{
    internal static class SqlClientDriverPropertiesResolver
    {
        internal static SqlClientDriverProperties Current =>
            Resolve(
                LocalAppContextSwitches.UseConnectionPoolV2,
                LocalAppContextSwitches.UseCompatibilityAsyncBehaviourConfigured,
                LocalAppContextSwitches.UseCompatibilityProcessSni);

        internal static SqlClientDriverProperties Resolve(
            bool useConnectionPoolV2,
            bool useCompatibilityAsyncBehaviour,
            bool useCompatibilityProcessSni)
        {
            SqlClientDriverProperties properties = SqlClientDriverProperties.None;

            if (useConnectionPoolV2)
            {
                properties |= SqlClientDriverProperties.ConnectionPoolV2;
            }

            if (useCompatibilityAsyncBehaviour)
            {
                properties |= SqlClientDriverProperties.UseCompatibilityAsyncBehaviour;
            }

            if (useCompatibilityProcessSni)
            {
                properties |= SqlClientDriverProperties.UseCompatibilityProcessSni;
            }

            return properties;
        }
    }
}
