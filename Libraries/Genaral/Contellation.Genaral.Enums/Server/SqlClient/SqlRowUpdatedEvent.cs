using System.Data;
using System.Data.Common;

namespace Contellation.Genaral.Enums.Server.SqlClient
{
    public sealed class SqlRowUpdatedEventArgs : RowUpdatedEventArgs
    {
        /// <include file='../../../../../../doc/snippets/Microsoft.Data.SqlClient/SqlRowUpdatedEventArgs.xml' path='docs/members[@name="SqlRowUpdatedEventArgs"]/ctor/*' />
        public SqlRowUpdatedEventArgs(DataRow row, IDbCommand command, StatementType statementType, DataTableMapping tableMapping)
        : base(row, command, statementType, tableMapping)
        {
        }

        /// <include file='../../../../../../doc/snippets/Microsoft.Data.SqlClient/SqlRowUpdatedEventArgs.xml' path='docs/members[@name="SqlRowUpdatedEventArgs"]/Command/*' />
        public new SqlCommand Command
        {
            get
            {
                return (SqlCommand)base.Command;
            }
        }
    }
}
