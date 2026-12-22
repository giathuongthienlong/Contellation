using Contellation.Genaral.Enums.Server;

#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal abstract class EncryptionAlgorithmFactory
    {
        internal abstract SqlClientEncryptionAlgorithm Create(SymmetricKey encryptionKey, EncryptionType encryptionType, string encryptionAlgorithm);
    }
}
