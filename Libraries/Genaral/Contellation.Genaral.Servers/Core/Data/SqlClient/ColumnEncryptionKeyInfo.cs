using System.Buffers.Binary;

namespace Core.Data.SqlClient
{
    internal class ColumnEncryptionKeyInfo
    {
        internal readonly byte[] DecryptedKeyBytes;
        internal readonly byte[] KeyIdBytes;
        internal readonly byte[] DatabaseIdBytes;
        internal readonly ulong KeyMetadataVersion;

        private static readonly string _decryptedKeyName = "DecryptedKey";
        private static readonly string _className = "ColumnEncryptionKeyInfo";
        private static readonly string _bytePackageName = "BytePackage";
        private static readonly string _serializeToBufferMethodName = "SerializeToBuffer";
        private static readonly string _startOffsetName = "StartOffset";

        internal ColumnEncryptionKeyInfo(byte[] decryptedKey, int databaseId, ulong keyMetadataVersion, int keyid)
        {
            if (decryptedKey == null)
            {
                throw SQL.NullArgumentInConstructorInternal(_decryptedKeyName, _className);
            }
            if (0 == decryptedKey.Length)
            {
                throw SQL.EmptyArgumentInConstructorInternal(_decryptedKeyName, _className);
            }

            DecryptedKeyBytes = decryptedKey;
            KeyMetadataVersion = keyMetadataVersion;

            ushort keyIdUShort;

            try
            {
                keyIdUShort = (ushort)keyid;
            }
            catch (Exception e)
            {
                throw SQL.InvalidKeyIdUnableToCastToUnsignedShort(keyid, e);
            }

            KeyIdBytes = BitConverter.GetBytes(keyIdUShort);

            uint databaseIdUInt;

            try
            {
                databaseIdUInt = (uint)databaseId;
            }
            catch (Exception e)
            {
                throw SQL.InvalidDatabaseIdUnableToCastToUnsignedInt(databaseId, e);
            }

            DatabaseIdBytes = BitConverter.GetBytes(databaseIdUInt);
        }

        internal int GetLengthForSerialization()
        {
            int lengthForSerialization = 0;
            lengthForSerialization += DecryptedKeyBytes.Length;
            lengthForSerialization += KeyIdBytes.Length;
            lengthForSerialization += DatabaseIdBytes.Length;
            lengthForSerialization += sizeof(ulong);
            return lengthForSerialization;
        }

        internal int SerializeToBuffer(byte[] bytePackage, int startOffset)
        {
            if (null == bytePackage)
            {
                throw SQL.NullArgumentInternal(_bytePackageName, _className, _serializeToBufferMethodName);
            }

            if (0 == bytePackage.Length)
            {
                throw SQL.EmptyArgumentInternal(_bytePackageName, _className, _serializeToBufferMethodName);
            }

            if (!(startOffset < bytePackage.Length))
            {
                throw SQL.OffsetOutOfBounds(_startOffsetName, _className, _serializeToBufferMethodName);
            }

            if ((bytePackage.Length - startOffset) < GetLengthForSerialization())
            {
                throw SQL.InsufficientBuffer(_bytePackageName, _className, _serializeToBufferMethodName);
            }

            Buffer.BlockCopy(DatabaseIdBytes, 0, bytePackage, startOffset, DatabaseIdBytes.Length);
            startOffset += DatabaseIdBytes.Length;
            BinaryPrimitives.WriteUInt64LittleEndian(bytePackage.AsSpan(startOffset), KeyMetadataVersion);
            startOffset += sizeof(ulong);
            Buffer.BlockCopy(KeyIdBytes, 0, bytePackage, startOffset, KeyIdBytes.Length);
            startOffset += KeyIdBytes.Length;
            Buffer.BlockCopy(DecryptedKeyBytes, 0, bytePackage, startOffset, DecryptedKeyBytes.Length);
            startOffset += DecryptedKeyBytes.Length;

            return startOffset;
        }
    }
}
