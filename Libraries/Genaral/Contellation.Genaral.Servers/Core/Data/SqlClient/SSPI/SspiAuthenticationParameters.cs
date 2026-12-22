namespace Core.Data.SqlClient
{
    public sealed class SspiAuthenticationParameters
    {
        public SspiAuthenticationParameters(
            string serverName,
            string resource,
            string? userId = null,
            string? databaseName = null,
            string? password = null)
        {
            ServerName = serverName;
            Resource = resource;
            UserId = userId;
            DatabaseName = databaseName;
            Password = password;
        }

        public string Resource { get; }

        public string ServerName { get; }

        public string? UserId { get; }

        public string? DatabaseName { get; }

        public string? Password { get; }
    }
}
