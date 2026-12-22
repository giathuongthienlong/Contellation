namespace Contellation.Genaral.Enums.Server.SqlClient
{

    [Flags]
    internal enum SqlClientDriverProperties : ulong
    {
        /// <summary>No tracked features are enabled.</summary>
        None = 0,

        /// <summary>
        ///   The connection pool V2 implementation
        ///   (<c>Switch.Microsoft.Data.SqlClient.UseConnectionPoolV2</c>) is
        ///   enabled.
        /// </summary>
        ConnectionPoolV2 = 1,

        /// <summary>
        ///   <c>Switch.Microsoft.Data.SqlClient.UseCompatibilityAsyncBehaviour</c>
        ///   is configured true, independently of the ProcessSni compatibility override.
        /// </summary>
        UseCompatibilityAsyncBehaviour = 2,

        /// <summary>
        ///   <c>Switch.Microsoft.Data.SqlClient.UseCompatibilityProcessSni</c>
        ///   is configured true.
        /// </summary>
        UseCompatibilityProcessSni = 4
    }
}
