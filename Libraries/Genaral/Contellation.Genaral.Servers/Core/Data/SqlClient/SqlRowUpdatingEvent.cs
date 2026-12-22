using System.Data;
using System.Data.Common;

namespace Core.Data.SqlClient
{
    public sealed class SqlRowUpdatingEventArgs : RowUpdatingEventArgs
    {
        public SqlRowUpdatingEventArgs(DataRow row, IDbCommand command, StatementType statementType, DataTableMapping tableMapping)
        : base(row, command, statementType, tableMapping)
        {
        }

        public new SqlCommand Command
        {
            get { return (base.Command as SqlCommand); }
            set { base.Command = value; }
        }

        protected override IDbCommand BaseCommand
        {
            get { return base.BaseCommand; }
            set { base.BaseCommand = (value as SqlCommand); }
        }
    }
}
