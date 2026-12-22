using Core.Data.SqlClient;
using Core.Data.SqlClient.Diagnostics;
using System.Runtime.CompilerServices;

namespace Contellation.Genaral.Structs.Servers
{
    internal ref struct DiagnosticScope : IDisposable
    {
        private const int CommandOperation = 1;
        private const int ConnectionOpenOperation = 2;

        private readonly object _context1;
        private readonly object _context2;
        private readonly SqlDiagnosticListener _diagnostics;
        private readonly int _operation;
        private readonly Guid _operationId;
        private readonly string _operationName;

        private Exception _exception;

        private DiagnosticScope(
            SqlDiagnosticListener diagnostics,
            int operation,
            Guid operationsId,
            string operationName,
            object context1,
            object context2)
        {
            _diagnostics = diagnostics;
            _operation = operation;
            _operationId = operationsId;
            _operationName = operationName;
            _context1 = context1;
            _context2 = context2;
            _exception = null;
        }

        public static DiagnosticScope CreateCommandScope(
            SqlDiagnosticListener diagnostics,
            SqlCommand command,
            SqlTransaction transaction,
            [CallerMemberName]
            string operationName = "")
        {
            Guid operationId = diagnostics.WriteCommandBefore(command, transaction, operationName);
            return new DiagnosticScope(diagnostics, CommandOperation, operationId, operationName, command, transaction);
        }

        public void Dispose()
        {
            switch (_operation)
            {
                case CommandOperation:
                    if (_exception != null)
                    {
                        _diagnostics.WriteCommandError(
                            _operationId,
                            (SqlCommand)_context1,
                            (SqlTransaction)_context2,
                            _exception,
                            _operationName);
                    }
                    else
                    {
                        _diagnostics.WriteCommandAfter(
                            _operationId,
                            (SqlCommand)_context1,
                            (SqlTransaction)_context2,
                            _operationName);
                    }
                    break;

                case ConnectionOpenOperation:
                    if (_exception != null)
                    {
                        _diagnostics.WriteConnectionOpenError(
                            _operationId,
                            (SqlConnection)_context1,
                            _exception,
                            _operationName);
                    }
                    else
                    {
                        _diagnostics.WriteConnectionOpenAfter(
                            _operationId,
                            (SqlConnection)_context1,
                            _operationName);
                    }
                    break;
            }
        }

        public void SetException(Exception ex)
        {
            _exception = ex;
        }
    }
}
