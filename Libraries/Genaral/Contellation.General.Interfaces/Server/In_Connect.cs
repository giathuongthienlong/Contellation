using Contellation.General.Interfaces.Server;

namespace Contellation.General
{
    public interface In_Connect
    {
        /// <summary>
        /// Gets or sets the connection string for the database connection.
        /// </summary>
        string StringConnect { get; set; }

        ///// <summary>
        ///// Gets or sets the SQL Server connection information.
        ///// </summary>
        //In_QuerySQLServer? Build { get; set; }

        /// <summary>
        /// Gets or sets the SQL Server connection information.
        /// </summary>
        In_SqlExecute? SqlExecute { get; set; }

        /// <summary>
        /// Builds a SQL Server connection string from the supplied connection values.
        /// </summary>
        /// <param name="_stringConnect">
        /// The values used to build the SQL Server connection string.
        /// <para> [0] Type connect ([0] = 0 => Local || [0] = 1 => Addess Connect) </para>
        /// <para> [1] Server name </para>
        /// <para> [2] Database name </para>
        /// <para> [3] User name </para>
        /// <para> [4] Password </para>
        /// </param>
        /// <returns>The SQL Server connection string.</returns>
        string StringConnectSqlServer(string[] _stringConnect);
    }
}
