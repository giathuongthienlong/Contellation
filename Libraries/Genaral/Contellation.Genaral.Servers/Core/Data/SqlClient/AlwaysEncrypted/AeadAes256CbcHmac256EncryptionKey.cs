using System.Diagnostics;
using System.Text;

#nullable enable
namespace Core.Data.SqlClient.AlwaysEncrypted
{
    internal sealed class AeadAes256CbcHmac256EncryptionKey : SymmetricKey
    {
        public const int KeySizeInBits = 256;

        public const int KeySizeInBytes = KeySizeInBits / 8;

        private const string KeySizeInBitsString = "256";

        private const string EncryptionKeySaltString = $"Microsoft SQL Server cell encryption key with encryption algorithm:{SqlAeadAes256CbcHmac256Algorithm.AlgorithmName} and key length:{KeySizeInBitsString}";

        private const string MacKeySaltString = $"Microsoft SQL Server cell MAC key with encryption algorithm:{SqlAeadAes256CbcHmac256Algorithm.AlgorithmName} and key length:{KeySizeInBitsString}";

        private const string IvKeySaltString = $"Microsoft SQL Server cell IV key with encryption algorithm:{SqlAeadAes256CbcHmac256Algorithm.AlgorithmName} and key length:{KeySizeInBitsString}";

        private static readonly byte[] s_encryptionKeySalt = Encoding.Unicode.GetBytes(EncryptionKeySaltString);
        private static readonly byte[] s_macKeySalt = Encoding.Unicode.GetBytes(MacKeySaltString);
        private static readonly byte[] s_ivKeySalt = Encoding.Unicode.GetBytes(IvKeySaltString);

#if DEBUG
        static AeadAes256CbcHmac256EncryptionKey()
        {
            Debug.Assert(KeySizeInBitsString == KeySizeInBits.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
#endif

        public AeadAes256CbcHmac256EncryptionKey(byte[] rootKey) : base(rootKey)
        {
            if (rootKey.Length != KeySizeInBytes)
            {
                throw SQL.InvalidKeySize(SqlAeadAes256CbcHmac256Algorithm.AlgorithmName,
                                         rootKey.Length,
                                         KeySizeInBytes);
            }

            byte[] buff1 = new byte[KeySizeInBytes];
            SqlSecurityUtility.GetHMACWithSHA256(s_encryptionKeySalt, RootKey, buff1);
            EncryptionKey = buff1;

            byte[] buff2 = new byte[KeySizeInBytes];
            SqlSecurityUtility.GetHMACWithSHA256(s_macKeySalt, RootKey, buff2);
            MacKey = buff2;

            byte[] buff3 = new byte[KeySizeInBytes];
            SqlSecurityUtility.GetHMACWithSHA256(s_ivKeySalt, RootKey, buff3);
            IvKey = buff3;
        }

        public byte[] EncryptionKey { get; }

        public byte[] MacKey { get; }

        public byte[] IvKey { get; }
    }
}
