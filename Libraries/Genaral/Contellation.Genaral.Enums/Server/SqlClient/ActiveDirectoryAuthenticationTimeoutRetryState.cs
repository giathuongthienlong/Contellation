namespace Contellation.Genaral.Enums.Server.SqlClient
{
    internal enum ActiveDirectoryAuthenticationTimeoutRetryState
    {
        NotStarted = 0,
        Retrying,
        HasLoggedIn,
    }
}
