namespace Core.Data.SqlClient.Connection
{
    internal class CachedContexts
    {
        #region Fields

        private SqlCommand.ExecuteNonQueryAsyncCallContext? _commandExecuteNonQueryAsyncContext;

        private SqlCommand.ExecuteReaderAsyncCallContext? _commandExecuteReaderAsyncContext;

        private SqlCommand.ExecuteXmlReaderAsyncCallContext? _commandExecuteXmlReaderAsyncContext;

        private SqlDataReader.IsDBNullAsyncCallContext? _dataReaderIsDbNullContext;

        private SqlDataReader.ReadAsyncCallContext? _dataReaderReadAsyncContext;

        private SqlDataReader.Snapshot? _dataReaderSnapshot;

        #endregion

        #region Access Methods

        internal SqlCommand.ExecuteNonQueryAsyncCallContext? TakeCommandExecuteNonQueryAsyncContext() =>
            Interlocked.Exchange(ref _commandExecuteNonQueryAsyncContext, null);

        internal SqlCommand.ExecuteReaderAsyncCallContext? TakeCommandExecuteReaderAsyncContext() =>
            Interlocked.Exchange(ref _commandExecuteReaderAsyncContext, null);

        internal SqlCommand.ExecuteXmlReaderAsyncCallContext? TakeCommandExecuteXmlReaderAsyncContext() =>
            Interlocked.Exchange(ref _commandExecuteXmlReaderAsyncContext, null);

        internal SqlDataReader.ReadAsyncCallContext? TakeDataReaderReadAsyncContext() =>
            Interlocked.Exchange(ref _dataReaderReadAsyncContext, null);

        internal SqlDataReader.IsDBNullAsyncCallContext? TakeDataReaderIsDbNullContext() =>
            Interlocked.Exchange(ref _dataReaderIsDbNullContext, null);

        internal SqlDataReader.Snapshot? TakeDataReaderSnapshot() =>
            Interlocked.Exchange(ref _dataReaderSnapshot, null);

        internal bool TrySetCommandExecuteNonQueryAsyncContext(SqlCommand.ExecuteNonQueryAsyncCallContext value) =>
            TrySetContext(value, ref _commandExecuteNonQueryAsyncContext);

        internal bool TrySetCommandExecuteReaderAsyncContext(SqlCommand.ExecuteReaderAsyncCallContext value) =>
            TrySetContext(value, ref _commandExecuteReaderAsyncContext);

        internal bool TrySetCommandExecuteXmlReaderAsyncContext(SqlCommand.ExecuteXmlReaderAsyncCallContext value) =>
            TrySetContext(value, ref _commandExecuteXmlReaderAsyncContext);

        internal bool TrySetDataReaderReadAsyncContext(SqlDataReader.ReadAsyncCallContext value) =>
            TrySetContext(value, ref _dataReaderReadAsyncContext);

        internal bool TrySetDataReaderIsDbNullContext(SqlDataReader.IsDBNullAsyncCallContext value) =>
            TrySetContext(value, ref _dataReaderIsDbNullContext);

        internal bool TrySetDataReaderSnapshot(SqlDataReader.Snapshot value) =>
            TrySetContext(value, ref _dataReaderSnapshot);

        #endregion

        private static bool TrySetContext<TContext>(TContext value, ref TContext? location)
            where TContext : class
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return Interlocked.CompareExchange(ref location, value, null) is null;
        }
    }
}
