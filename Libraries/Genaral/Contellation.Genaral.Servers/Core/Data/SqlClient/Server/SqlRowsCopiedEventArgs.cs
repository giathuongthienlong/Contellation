namespace Core.Data.SqlClient.Server
{
    public class SqlRowsCopiedEventArgs : EventArgs
    {
        private bool _abort;
        private readonly long _rowsCopied;

        public SqlRowsCopiedEventArgs(long rowsCopied) => _rowsCopied = rowsCopied;

        public bool Abort
        {
            get => _abort;
            set => _abort = value;
        }

        public long RowsCopied => unchecked((int)_rowsCopied);
    }
}
