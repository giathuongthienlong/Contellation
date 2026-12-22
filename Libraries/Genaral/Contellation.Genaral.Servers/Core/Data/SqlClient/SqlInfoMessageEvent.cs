using Contellation.General.Exceptions.Server;

namespace Core.Data.SqlClient
{
    public sealed class SqlInfoMessageEventArgs : EventArgs
    {
        private readonly SqlException _exception;

        internal SqlInfoMessageEventArgs(SqlException exception)
        {
            _exception = exception;
        }

        public SqlErrorCollection Errors => _exception.Errors;

        // MDAC 65548
        private bool ShouldSerializeErrors() => _exception != null && (0 < _exception.Errors.Count);

        public string Message => _exception.Message;

        // MDAC 68482
        public string Source => _exception.Source;

        // MDAC 68482
        public override string ToString() => Message;
    }
}
