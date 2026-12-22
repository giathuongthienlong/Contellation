using Contellation.Genaral.Enums.Server;

namespace Core.Data.SqlClient
{
    public sealed class SqlBulkCopyColumnOrderHint
    {
        public SqlBulkCopyColumnOrderHint(string column, SortOrder sortOrder)
        {
            Column = column;
            SortOrder = sortOrder;
        }

        private string _columnName;
        private SortOrder _sortOrder;

        internal event EventHandler<string> NameChanging;

        public string Column
        {
            get => _columnName ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw SQL.BulkLoadNullEmptyColumnName(nameof(Column));
                }
                // Do nothing if column name is the same
                if (_columnName != value)
                {
                    OnNameChanging(value);
                    _columnName = value;
                }
            }
        }

        public SortOrder SortOrder
        {
            get => _sortOrder;
            set
            {
                if (value != SortOrder.Unspecified)
                {
                    _sortOrder = value;
                }
                else
                {
                    throw SQL.BulkLoadUnspecifiedSortOrder();
                }
            }
        }

        private void OnNameChanging(string newName)
        {
            var handler = NameChanging;
            handler?.Invoke(this, newName);
        }
    }
}
