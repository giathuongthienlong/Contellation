
#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal class SymmetricKey
    {
        public SymmetricKey(byte[]? rootKey)
        {
            if (rootKey is null || rootKey.Length == 0)
            {
                throw SQL.NullColumnEncryptionKeySysErr();
            }

            RootKey = rootKey;
        }

        public byte[] RootKey { get; }
    }
}
