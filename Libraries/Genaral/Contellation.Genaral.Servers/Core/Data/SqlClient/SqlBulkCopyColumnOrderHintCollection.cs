using Contellation.Genaral.Enums.Server;
using System.Collections;

namespace Core.Data.SqlClient
{
    public sealed class SqlBulkCopyColumnOrderHintCollection : CollectionBase
    {
        private readonly HashSet<string> _columnNames = new HashSet<string>();

        public SqlBulkCopyColumnOrderHint this[int index] => (SqlBulkCopyColumnOrderHint)List[index];

        public SqlBulkCopyColumnOrderHint Add(SqlBulkCopyColumnOrderHint columnOrderHint)
        {
            if (columnOrderHint == null)
            {
                throw new ArgumentNullException(nameof(columnOrderHint));
            }
            if (string.IsNullOrEmpty(columnOrderHint.Column) ||
                columnOrderHint.SortOrder == SortOrder.Unspecified)
            {
                throw SQL.BulkLoadInvalidOrderHint();
            }
            RegisterColumnName(columnOrderHint, columnOrderHint.Column);
            InnerList.Add(columnOrderHint);
            return columnOrderHint;
        }

        public SqlBulkCopyColumnOrderHint Add(string column, SortOrder sortOrder) => Add(new SqlBulkCopyColumnOrderHint(column, sortOrder));

        public new void Clear() => base.Clear();

        /// <summary>
        /// Invoked before the collection is cleared using Clear(). Unregisters each order hint.
        /// </summary>
        protected override void OnClear()
        {
            foreach (SqlBulkCopyColumnOrderHint orderHint in InnerList)
            {
                UnregisterColumnName(orderHint, orderHint.Column);
            }
        }

        public bool Contains(SqlBulkCopyColumnOrderHint value) => InnerList.Contains(value);

        public void CopyTo(SqlBulkCopyColumnOrderHint[] array, int index) => InnerList.CopyTo(array, index);

        public int IndexOf(SqlBulkCopyColumnOrderHint value) => InnerList.IndexOf(value);

        public void Insert(int index, SqlBulkCopyColumnOrderHint columnOrderHint)
        {
            // Try inserting into an invalid index to throw an exception
            if (index < 0 || index > InnerList.Count)
            {
                InnerList.Insert(index, columnOrderHint);
            }
            if (columnOrderHint == null)
            {
                throw new ArgumentNullException(nameof(columnOrderHint));
            }
            RegisterColumnName(columnOrderHint, columnOrderHint.Column);
            InnerList.Insert(index, columnOrderHint);
        }

        public void Remove(SqlBulkCopyColumnOrderHint columnOrderHint)
        {
            if (columnOrderHint == null)
            {
                throw new ArgumentNullException(nameof(columnOrderHint));
            }
            List.Remove(columnOrderHint);
        }

        public new void RemoveAt(int index) => base.RemoveAt(index);

        protected override void OnRemove(int index, object value)
        {
            if (value is SqlBulkCopyColumnOrderHint orderHint)
            {
                UnregisterColumnName(orderHint, orderHint.Column);
            }
            else
            {
                throw new ArgumentNullException(nameof(orderHint));
            }
        }

        private void ColumnNameChanging(object sender, string newName)
        {
            if (sender is SqlBulkCopyColumnOrderHint orderHint)
            {
                if (_columnNames.Contains(newName))
                {
                    throw SQL.BulkLoadOrderHintDuplicateColumn(newName);
                }
                UnregisterColumnName(orderHint, orderHint.Column);
                RegisterColumnName(orderHint, newName);
            }
        }

        private void RegisterColumnName(SqlBulkCopyColumnOrderHint orderHint, string columnName)
        {
            if (_columnNames.Contains(columnName))
            {
                throw SQL.BulkLoadOrderHintDuplicateColumn(orderHint.Column);
            }
            _columnNames.Add(columnName);
            orderHint.NameChanging += ColumnNameChanging;
        }

        private void UnregisterColumnName(SqlBulkCopyColumnOrderHint orderHint, string columnName)
        {
            if (Contains(orderHint))
            {
                _columnNames.Remove(columnName);
                orderHint.NameChanging -= ColumnNameChanging;
            }
        }
    }
}
