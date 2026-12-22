namespace Contellation.Genaral.Enums.Server
{
    internal enum TransactionRequest
    {
        Begin,
        Promote,
        Commit,
        Rollback,
        IfRollback,
        Save
    }
}
