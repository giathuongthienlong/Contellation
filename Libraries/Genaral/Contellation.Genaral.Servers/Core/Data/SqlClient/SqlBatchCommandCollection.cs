using System.Data.Common;

namespace Core.Data.SqlClient
{
    public class SqlBatchCommandCollection :
#if NET
        DbBatchCommandCollection,
#endif
        IList<SqlBatchCommand>
    {
        readonly List<SqlBatchCommand> _list;

        internal SqlBatchCommandCollection(List<SqlBatchCommand> batchCommands)
        {
            _list = batchCommands;
        }

        public
#if NET
        override
#endif
        int Count => _list.Count;

        public
#if NET
        override
#endif
        bool IsReadOnly => false;

        public
#if NET
        override
#endif
        void Clear() => _list.Clear();

        public
#if NET
        override
#endif
        void RemoveAt(int index) => _list.RemoveAt(index);

        public
#if NET
        new
#endif
        SqlBatchCommand this[int index]
        {
            get => _list[index];
            set => _list[index] = value;
        }

#if NET
        public override IEnumerator<DbBatchCommand> GetEnumerator() => _list.GetEnumerator();

        public override void Add(DbBatchCommand item) => Add((SqlBatchCommand)item);

        public override bool Contains(DbBatchCommand item) => Contains((SqlBatchCommand)item);

        public override void CopyTo(DbBatchCommand[] array, int arrayIndex)
        {
            SqlBatchCommand[] target = (SqlBatchCommand[])array;
            CopyTo(target, arrayIndex);
        }

        public override int IndexOf(DbBatchCommand item) => IndexOf((SqlBatchCommand)item);

        public override void Insert(int index, DbBatchCommand item) => Insert(index, (SqlBatchCommand)item);

        public override bool Remove(DbBatchCommand item) => Remove((SqlBatchCommand)item);

        protected override DbBatchCommand GetBatchCommand(int index) => _list[index];

        protected override void SetBatchCommand(int index, DbBatchCommand batchCommand)
            => _list[index] = (SqlBatchCommand)batchCommand;
#else
        IEnumerator IEnumerable.GetEnumerator() => _list.GetEnumerator();
#endif

        IEnumerator<SqlBatchCommand> IEnumerable<SqlBatchCommand>.GetEnumerator() => _list.GetEnumerator();

        public void Add(SqlBatchCommand item) => _list.Add(item);

        public bool Contains(SqlBatchCommand item) => _list.Contains(item);

        public void CopyTo(SqlBatchCommand[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

        public int IndexOf(SqlBatchCommand item) => _list.IndexOf(item);

        public void Insert(int index, SqlBatchCommand item) => _list.Insert(index, item);

        public bool Remove(SqlBatchCommand item) => _list.Remove(item);

        SqlBatchCommand IList<SqlBatchCommand>.this[int index]
        {
            get => _list[index];
            set => _list[index] = value;
        }
    }
}
