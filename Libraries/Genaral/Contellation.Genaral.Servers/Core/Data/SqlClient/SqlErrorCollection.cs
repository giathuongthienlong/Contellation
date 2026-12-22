using System.Collections;
using System.ComponentModel;

namespace Core.Data.SqlClient
{
    [Serializable, ListBindable(false)]
    public sealed class SqlErrorCollection : ICollection
    {
        private readonly List<object> _errors = new List<object>();

        internal SqlErrorCollection() { }

        public void CopyTo(Array array, int index) => ((ICollection)_errors).CopyTo(array, index);

        public void CopyTo(SqlError[] array, int index) => _errors.CopyTo(array, index);

        public int Count => _errors.Count;

        object ICollection.SyncRoot => this;

        bool ICollection.IsSynchronized => false;

        public SqlError this[int index] => (SqlError)_errors[index];

        public IEnumerator GetEnumerator() => _errors.GetEnumerator();

        internal SqlErrorCollection Add(SqlError error)
        {
            _errors.Add(error);
            return this;
        }
    }
}
