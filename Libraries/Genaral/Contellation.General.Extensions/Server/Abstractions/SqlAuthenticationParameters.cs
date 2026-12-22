using Contellation.Genaral.Enums.Server;

namespace Contellation.General.Extensions.Server
{
    public sealed class SqlAuthenticationParameters
    {
        public SqlAuthenticationParameters(
            SqlAuthenticationMethod authenticationMethod,
            string serverName,
            string databaseName,
            string resource,
            string authority,
            string? userId,
            string? password,
            Guid connectionId,
            int connectionTimeout)
        {
            AuthenticationMethod = authenticationMethod;
            ServerName = serverName;
            DatabaseName = databaseName;
            Resource = resource;
            Authority = authority;
            UserId = userId;
            Password = password;
            ConnectionId = connectionId;
            ConnectionTimeout = connectionTimeout;
        }

        public SqlAuthenticationMethod AuthenticationMethod { get; }

        public string Resource { get; }

        public string Authority { get; }

        public string? UserId { get; }

        public string? Password { get; }

        public Guid ConnectionId { get; }

        public string ServerName { get; }

        public string DatabaseName { get; }

        public int ConnectionTimeout { get; }
    }
}
