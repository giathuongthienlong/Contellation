using Contellation.Genaral.Enums.Server;
using Contellation.Genaral.Heplers.Server;
using Core.Data.SqlClient.AlwaysEncrypted;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Core.Data.SqlClient
{
    internal sealed partial class EnclaveDelegate
    {
        private static readonly EnclaveDelegate s_enclaveDelegate = new EnclaveDelegate();

        private readonly object _lock;

        public static EnclaveDelegate Instance => s_enclaveDelegate;

        private EnclaveDelegate()
        {
            _lock = new object();
        }

        private byte[] GetUintBytes(string enclaveType, int intValue, string variableName)
        {
            try
            {
                uint attestationProtocol = Convert.ToUInt32(intValue);
                return BitConverter.GetBytes(attestationProtocol);
            }
            catch (Exception e)
            {
                throw SQL.InvalidAttestationParameterUnableToConvertToUnsignedInt(
                    variableName, intValue, enclaveType, e);
            }
        }

        private List<ColumnEncryptionKeyInfo> GetDecryptedKeysToBeSentToEnclave(ConcurrentDictionary<int, SqlTceCipherInfoEntry> keysTobeSentToEnclave, string serverName, SqlConnection connection, SqlCommand command)
        {
            List<ColumnEncryptionKeyInfo> decryptedKeysToBeSentToEnclave = new List<ColumnEncryptionKeyInfo>();

            foreach (SqlTceCipherInfoEntry cipherInfo in keysTobeSentToEnclave.Values)
            {
                (SymmetricKey sqlClientSymmetricKey, _) = SqlSecurityUtility.DecryptSymmetricKey(
                    cipherInfo, connection, command, isAsync: false, CancellationToken.None)
                    .GetAwaiter().GetResult();

                if (sqlClientSymmetricKey == null)
                {
                    throw SQL.NullArgumentInternal(nameof(sqlClientSymmetricKey), nameof(EnclaveDelegate), nameof(GetDecryptedKeysToBeSentToEnclave));
                }
                if (cipherInfo.ColumnEncryptionKeyValues == null)
                {
                    throw SQL.NullArgumentInternal(nameof(cipherInfo.ColumnEncryptionKeyValues), nameof(EnclaveDelegate), nameof(GetDecryptedKeysToBeSentToEnclave));
                }
                if (!(cipherInfo.ColumnEncryptionKeyValues.Count > 0))
                {
                    throw SQL.ColumnEncryptionKeysNotFound();
                }

                decryptedKeysToBeSentToEnclave.Add(
                    new ColumnEncryptionKeyInfo(
                        sqlClientSymmetricKey.RootKey,
                        cipherInfo.ColumnEncryptionKeyValues[0].databaseId,
                        cipherInfo.ColumnEncryptionKeyValues[0].cekMdVersion,
                        cipherInfo.ColumnEncryptionKeyValues[0].cekId
                    )
                );
            }
            return decryptedKeysToBeSentToEnclave;
        }

        private byte[] GenerateBytePackageForKeys(long enclaveSessionCounter, byte[] queryStringHashBytes, List<ColumnEncryptionKeyInfo> keys)
        {

            Guid guid = Guid.NewGuid();
            byte[] guidBytes = guid.ToByteArray();
            byte[] counterBytes = BitConverter.GetBytes(enclaveSessionCounter);

            int lengthOfByteArrayToAllocate = guidBytes.Length;
            lengthOfByteArrayToAllocate += counterBytes.Length;
            lengthOfByteArrayToAllocate += queryStringHashBytes.Length;

            foreach (ColumnEncryptionKeyInfo key in keys)
            {
                lengthOfByteArrayToAllocate += key.GetLengthForSerialization();
            }

            byte[] bytePackage = new byte[lengthOfByteArrayToAllocate];
            int startOffset = 0;

            Buffer.BlockCopy(guidBytes, 0, bytePackage, startOffset, guidBytes.Length);
            startOffset += guidBytes.Length;

            Buffer.BlockCopy(counterBytes, 0, bytePackage, startOffset, counterBytes.Length);
            startOffset += counterBytes.Length;

            Buffer.BlockCopy(queryStringHashBytes, 0, bytePackage, startOffset, queryStringHashBytes.Length);
            startOffset += queryStringHashBytes.Length;

            foreach (ColumnEncryptionKeyInfo key in keys)
            {
                startOffset = key.SerializeToBuffer(bytePackage, startOffset);
            }

            return bytePackage;
        }

        private byte[] EncryptBytePackage(byte[] bytePackage, byte[] sessionKey, string serverName)
        {
            if (sessionKey == null)
            {
                throw SQL.NullArgumentInternal(nameof(sessionKey), nameof(EnclaveDelegate), nameof(EncryptBytePackage));
            }
            if (sessionKey.Length == 0)
            {
                throw SQL.EmptyArgumentInternal(nameof(sessionKey), nameof(EnclaveDelegate), nameof(EncryptBytePackage));
            }

            try
            {
                SymmetricKey symmetricKey = new SymmetricKey(sessionKey);
                SqlClientEncryptionAlgorithm sqlClientEncryptionAlgorithm = AeadAes256CbcHmac256Factory.Instance.Create(
                    symmetricKey,
                    EncryptionType.Randomized,
                    SqlAeadAes256CbcHmac256Algorithm.AlgorithmName
                );
                return sqlClientEncryptionAlgorithm.EncryptData(bytePackage);
            }
            catch (Exception e)
            {
                throw SQL.FailedToEncryptRegisterRulesBytePackage(e);
            }
        }

        private byte[] CombineByteArrays(byte[] arr1, byte[] arr2)
        {
            int length = arr1.Length + arr2.Length;
            byte[] combinedArray = new byte[length];

            Buffer.BlockCopy(arr1, 0, combinedArray, 0, arr1.Length);
            Buffer.BlockCopy(arr2, 0, combinedArray, arr1.Length, arr2.Length);

            return combinedArray;
        }

        private byte[] CombineByteArrays(byte[] arr1, byte[] arr2, byte[] arr3, byte[] arr4, byte[] arr5)
        {
            int length = arr1.Length + arr2.Length + arr3.Length + arr4.Length + arr5.Length;
            byte[] combinedArray = new byte[length];

            Buffer.BlockCopy(arr1, 0, combinedArray, 0, arr1.Length);
            int copied = arr1.Length;
            Buffer.BlockCopy(arr2, 0, combinedArray, copied, arr2.Length);
            copied += arr2.Length;
            Buffer.BlockCopy(arr3, 0, combinedArray, copied, arr3.Length);
            copied += arr3.Length;
            Buffer.BlockCopy(arr4, 0, combinedArray, copied, arr4.Length);
            copied += arr4.Length;
            Buffer.BlockCopy(arr5, 0, combinedArray, copied, arr5.Length);

            return combinedArray;
        }

        private byte[] ComputeQueryStringHash(string queryString)
        {
            if (string.IsNullOrWhiteSpace(queryString))
            {
                if (queryString == null)
                {
                    throw SQL.NullArgumentInternal(nameof(queryString), nameof(EnclaveDelegate), nameof(ComputeQueryStringHash));
                }
                else
                {
                    throw SQL.EmptyArgumentInternal(nameof(queryString), nameof(EnclaveDelegate), nameof(ComputeQueryStringHash));
                }
            }

            byte[] queryStringBytes = Encoding.Unicode.GetBytes(queryString);

            byte[] hash;
            using (SHA256 sha256 = SHA256.Create())
            {
                sha256.TransformFinalBlock(queryStringBytes, 0, queryStringBytes.Length);
                hash = sha256.Hash;
            }
            return hash;
        }

        internal class RetryableEnclaveQueryExecutionException : Exception
        {
            internal RetryableEnclaveQueryExecutionException(string message, Exception innerException) : base(message, innerException) { }
        }
    }
}
