using Core.Data.SqlClient.Parser;
using Core.Data.SqlClient.Parser.Tokens;
using System.Diagnostics;
using System.Globalization;

namespace Core.Data.SqlClient.Connection
{
    internal sealed class ServerInfo
    {
        #region Constructors

        internal ServerInfo(SqlConnectionOptions userOptions)
            : this(userOptions, userOptions.DataSource, userOptions.ServerSPN) { }

        internal ServerInfo(SqlConnectionOptions userOptions, string serverName, string serverSpn)
            : this(userOptions, serverName)
        {
            ServerSPN = serverSpn;
        }

        private ServerInfo(SqlConnectionOptions userOptions, string serverName)
        {
            Debug.Assert(userOptions != null);
            Debug.Assert(serverName != null, "server name should never be null");

            UserServerName = serverName ?? string.Empty;

#if NET
            UserProtocol = string.Empty;
#else
            UserProtocol = userOptions.NetworkLibrary;
#endif

            ResolvedDatabaseName = userOptions.InitialCatalog;
            PreRoutingServerName = null;
        }

        internal ServerInfo(
            SqlConnectionOptions userOptions,
            TdsEnvChangeRoutingInfo routingInfo,
            string preRoutingServerName,
            string serverSpn)
        {
            Debug.Assert(userOptions != null && routingInfo != null);
            Debug.Assert(routingInfo.ServerName != null, "server name should never be null");

            // Ensure user server name is not null
            // NOTE: string.Format should be used here to ensure invariant culture is used for port number.
            UserServerName = routingInfo == null || routingInfo.ServerName == null
                ? string.Empty
                : string.Format(CultureInfo.InvariantCulture, "{0},{1}", routingInfo.ServerName, routingInfo.Port);

            PreRoutingServerName = preRoutingServerName;
            UserProtocol = TdsEnums.TCP;
            SetDerivedNames(UserProtocol, UserServerName);
            ResolvedDatabaseName = routingInfo?.DatabaseName ?? userOptions.InitialCatalog;
            ServerSPN = serverSpn;
        }

        #endregion

        #region Properties

        internal string ExtendedServerName { get; private set; }

        internal string PreRoutingServerName { get; private set; }

        internal string ResolvedDatabaseName { get; private set; }

        internal string ResolvedServerName { get; private set; }

        internal string ServerSPN { get; private set; }

        internal string UserServerName { get; private set; }

        internal string UserProtocol { get; private set; }

        #endregion

        internal void SetDerivedNames(string protocol, string serverName)
        {
            ExtendedServerName = !string.IsNullOrEmpty(protocol)
                ? $"{protocol}:{serverName}"
                : serverName;
            ResolvedServerName = serverName;
        }
    }
}
