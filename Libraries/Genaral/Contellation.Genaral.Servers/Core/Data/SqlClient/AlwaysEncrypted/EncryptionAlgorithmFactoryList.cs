using Contellation.Genaral.Enums.Server;

#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal static class EncryptionAlgorithmFactoryList
    {
        public const string RegisteredCipherAlgorithmNames = $"'{SqlAeadAes256CbcHmac256Algorithm.AlgorithmName}'";

        public static void GetAlgorithm(SymmetricKey key, byte type, string algorithmName, out SqlClientEncryptionAlgorithm encryptionAlgorithm)
        {
            EncryptionAlgorithmFactory factory = algorithmName switch
            {
                SqlAeadAes256CbcHmac256Algorithm.AlgorithmName => AeadAes256CbcHmac256Factory.Instance,
                _ => throw SQL.UnknownColumnEncryptionAlgorithm(algorithmName, RegisteredCipherAlgorithmNames)
            };

            encryptionAlgorithm = factory.Create(key, (EncryptionType)type, algorithmName);
        }
    }
}
