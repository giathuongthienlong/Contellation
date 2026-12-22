using Contellation.Genaral.Enums.Server;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal sealed class AeadAes256CbcHmac256Factory : EncryptionAlgorithmFactory
    {
        private static readonly AeadAes256CbcHmac256Factory s_singletonInstance = new();

        private readonly ConcurrentDictionary<string, SqlAeadAes256CbcHmac256Algorithm> _encryptionAlgorithms =
            new(concurrencyLevel: 4 * Environment.ProcessorCount , capacity: 2);

        private AeadAes256CbcHmac256Factory() { }

        public static AeadAes256CbcHmac256Factory Instance => s_singletonInstance;

        internal override SqlClientEncryptionAlgorithm Create(SymmetricKey encryptionKey, EncryptionType encryptionType, string encryptionAlgorithm)
        {
            Debug.Assert(string.Equals(encryptionAlgorithm, SqlAeadAes256CbcHmac256Algorithm.AlgorithmName, StringComparison.OrdinalIgnoreCase));

            if (encryptionType is not EncryptionType.Deterministic and not EncryptionType.Randomized)
            {
                throw SQL.InvalidEncryptionType(SqlAeadAes256CbcHmac256Algorithm.AlgorithmName,
                                                encryptionType,
                                                EncryptionType.Deterministic,
                                                EncryptionType.Randomized);
            }

            int capacity = SqlSecurityUtility.GetBase64LengthFromByteLength(encryptionKey.RootKey.Length) + 4 ;
            StringBuilder algorithmKeyBuilder = new(Convert.ToBase64String(encryptionKey.RootKey), capacity);

            algorithmKeyBuilder.Append(':');
            algorithmKeyBuilder.Append((int)encryptionType);
            algorithmKeyBuilder.Append(':');
            algorithmKeyBuilder.Append(SqlAeadAes256CbcHmac256Algorithm.CurrentVersion);

            string algorithmKey = algorithmKeyBuilder.ToString();

            Debug.Assert(algorithmKey.Length <= capacity, "We needed to allocate a larger array");

            if (!_encryptionAlgorithms.TryGetValue(algorithmKey, out SqlAeadAes256CbcHmac256Algorithm? aesAlgorithm))
            {
                AeadAes256CbcHmac256EncryptionKey encryptedKey = new(encryptionKey.RootKey);
                aesAlgorithm = new SqlAeadAes256CbcHmac256Algorithm(encryptedKey, encryptionType, SqlAeadAes256CbcHmac256Algorithm.CurrentVersion);

                _encryptionAlgorithms.TryAdd(algorithmKey, aesAlgorithm);
            }

            return aesAlgorithm;
        }
    }
}
