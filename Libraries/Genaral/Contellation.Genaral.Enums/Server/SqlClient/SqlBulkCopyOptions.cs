namespace Contellation.Genaral.Enums.Server.SqlClient
{
    [Flags]
    public enum SqlBulkCopyOptions
    {
        Default = 0,

        KeepIdentity = 1 << 0,

        CheckConstraints = 1 << 1,

        TableLock = 1 << 2,

        KeepNulls = 1 << 3,

        FireTriggers = 1 << 4,

        UseInternalTransaction = 1 << 5,

        AllowEncryptedValueModifications = 1 << 6,

        CacheMetadata = 1 << 7,
    }
}
