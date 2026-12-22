using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Contellation.Genaral.Structs.Servers
{
    internal readonly ref struct EncryptedColumnEncryptionKeyParameters : IDisposable
    {
        private const byte AlgorithmVersion = 0x01;

        private const int AlgorithmOffset = 0;
        private const int KeyPathLengthOffset = AlgorithmOffset + sizeof(byte);
        private const int CiphertextLengthOffset = KeyPathLengthOffset + sizeof(ushort);
        private const int KeyPathOffset = CiphertextLengthOffset + sizeof(ushort);

#if NET
        private const int HashSize = SHA256.HashSizeInBytes;
#else
    private const int HashSize = 32;
#endif

        private static readonly HashAlgorithmName s_hashAlgorithm = HashAlgorithmName.SHA256;

        private readonly RSA _rsa;
        private readonly int _rsaKeySize;
        private readonly string _keyPath;
        private readonly string _keyType;
        private readonly string _keyPathReference;

        public EncryptedColumnEncryptionKeyParameters(RSA rsa, string keyPath, string keyType, string keyPathReference)
        {
            _rsa = rsa;
            _rsaKeySize = rsa.KeySize / 8;
            _keyPath = keyPath;

            Debug.Assert(keyType is SqlColumnEncryptionCertificateStoreProvider.MasterKeyType
                or SqlColumnEncryptionCngProvider.MasterKeyType or SqlColumnEncryptionCspProvider.MasterKeyType);
            Debug.Assert(keyPathReference is SqlColumnEncryptionCertificateStoreProvider.KeyPathReference
                or SqlColumnEncryptionCngProvider.KeyPathReference or SqlColumnEncryptionCspProvider.KeyPathReference);
            _keyType = keyType;
            _keyPathReference = keyPathReference;
        }

        public byte[] Encrypt(byte[] columnEncryptionKey)
        {
            ushort keyPathSize = (ushort)Encoding.Unicode.GetByteCount(_keyPath);
            int signatureSize = _rsaKeySize;
            int cekSize = sizeof(byte) + sizeof(ushort) + sizeof(ushort) + keyPathSize + _rsaKeySize + signatureSize;
            byte[] encryptedColumnEncryptionKey = new byte[cekSize];
            int bytesWritten;
            int cipherTextOffset = KeyPathOffset + keyPathSize;
            int signatureOffset = cipherTextOffset + _rsaKeySize;

            encryptedColumnEncryptionKey[AlgorithmOffset] = AlgorithmVersion;

            BinaryPrimitives.WriteUInt16LittleEndian(encryptedColumnEncryptionKey.AsSpan(KeyPathLengthOffset), keyPathSize);
            BinaryPrimitives.WriteUInt16LittleEndian(encryptedColumnEncryptionKey.AsSpan(CiphertextLengthOffset), (ushort)_rsaKeySize);

            bytesWritten = Encoding.Unicode.GetBytes(_keyPath, 0, _keyPath.Length, encryptedColumnEncryptionKey, KeyPathOffset);
            Debug.Assert(bytesWritten == keyPathSize, @"Key path length does not match the expected length.");

#if NET
            bytesWritten = _rsa.Encrypt(columnEncryptionKey, encryptedColumnEncryptionKey.AsSpan(cipherTextOffset), RSAEncryptionPadding.OaepSHA1);
#else
        byte[] cipherText = _rsa.Encrypt(columnEncryptionKey, RSAEncryptionPadding.OaepSHA1);
        bytesWritten = cipherText.Length;

        Buffer.BlockCopy(cipherText, 0, encryptedColumnEncryptionKey, cipherTextOffset, bytesWritten);
#endif
            Debug.Assert(bytesWritten == _rsaKeySize, @"Ciphertext length does not match the RSA key size.");

#if NET
            Span<byte> hash = stackalloc byte[HashSize];
            bytesWritten = SHA256.HashData(encryptedColumnEncryptionKey.AsSpan(0, signatureOffset), hash);
            Debug.Assert(bytesWritten == HashSize, @"Hash size does not match the expected size.");

            bytesWritten = _keyType == SqlColumnEncryptionCertificateStoreProvider.MasterKeyType
                ? _rsa.SignHash(hash, encryptedColumnEncryptionKey.AsSpan(signatureOffset), s_hashAlgorithm, RSASignaturePadding.Pkcs1)
                : _rsa.SignData(hash, encryptedColumnEncryptionKey.AsSpan(signatureOffset), s_hashAlgorithm, RSASignaturePadding.Pkcs1);
            Debug.Assert(bytesWritten == _rsaKeySize, @"Signature length does not match the RSA key size.");

#else
        byte[] hash;
        using (SHA256 sha256 = SHA256.Create())
        {
            sha256.TransformFinalBlock(encryptedColumnEncryptionKey, 0, signatureOffset);
            hash = sha256.Hash;
        }
        bytesWritten = hash.Length;
        Debug.Assert(bytesWritten == HashSize, @"Hash size does not match the expected size.");

        byte[] signedHash = _keyType == SqlColumnEncryptionCertificateStoreProvider.MasterKeyType
            ? _rsa.SignHash(hash, s_hashAlgorithm, RSASignaturePadding.Pkcs1)
            : _rsa.SignData(hash, s_hashAlgorithm, RSASignaturePadding.Pkcs1);
        bytesWritten = signedHash.Length;
        Debug.Assert(bytesWritten == _rsaKeySize, @"Signature length does not match the RSA key size.");

        Buffer.BlockCopy(signedHash, 0, encryptedColumnEncryptionKey, signatureOffset, bytesWritten);
#endif

            return encryptedColumnEncryptionKey;
        }

        public byte[] Decrypt(byte[] encryptedCek)
        {
            if (encryptedCek[AlgorithmOffset] != AlgorithmVersion)
            {
                throw SQL.InvalidAlgorithmVersionInEncryptedCEK(encryptedCek[AlgorithmOffset], AlgorithmVersion);
            }

            ushort keyPathLength = BinaryPrimitives.ReadUInt16LittleEndian(encryptedCek.AsSpan(KeyPathLengthOffset));

            ushort cipherTextLength = BinaryPrimitives.ReadUInt16LittleEndian(encryptedCek.AsSpan(CiphertextLengthOffset));

            if (cipherTextLength != _rsaKeySize)
            {
                throw SQL.InvalidCiphertextLengthInEncryptedCEK(_keyType, _keyPathReference, cipherTextLength, _rsaKeySize, _keyPath);
            }

            int cipherTextOffset = KeyPathOffset + keyPathLength;
            int signatureOffset = cipherTextOffset + cipherTextLength;
            int signatureLength = encryptedCek.Length - signatureOffset;

            if (signatureLength != _rsaKeySize)
            {
                throw SQL.InvalidSignatureInEncryptedCEK(_keyType, _keyPathReference, signatureLength, _rsaKeySize, _keyPath);
            }

#if NET
            Span<byte> cipherText = encryptedCek.AsSpan(cipherTextOffset, cipherTextLength);
            Span<byte> signature = encryptedCek.AsSpan(signatureOffset);

            Span<byte> hash = stackalloc byte[HashSize];
            SHA256.HashData(encryptedCek.AsSpan(0, signatureOffset), hash);
#else
        byte[] cipherText = new byte[cipherTextLength];
        Buffer.BlockCopy(encryptedCek, cipherTextOffset, cipherText, 0, cipherText.Length);

        byte[] signature = new byte[signatureLength];
        Buffer.BlockCopy(encryptedCek, signatureOffset, signature, 0, signature.Length);

        byte[] hash;
        using (SHA256 sha256 = SHA256.Create())
        {
            sha256.TransformFinalBlock(encryptedCek, 0, signatureOffset);
            hash = sha256.Hash;
        }
        Debug.Assert(hash.Length == HashSize, @"hash length should be same as the signature length while decrypting encrypted column encryption key.");
#endif

            bool dataVerified = _keyType == SqlColumnEncryptionCertificateStoreProvider.MasterKeyType
                ? _rsa.VerifyHash(hash, signature, s_hashAlgorithm, RSASignaturePadding.Pkcs1)
                : _rsa.VerifyData(hash, signature, s_hashAlgorithm, RSASignaturePadding.Pkcs1);

            if (!dataVerified)
            {
                throw SQL.InvalidSignature(_keyPath, _keyType);
            }

            return _rsa.Decrypt(cipherText, RSAEncryptionPadding.OaepSHA1);
        }

        public void Dispose() =>
            _rsa.Dispose();
    }
}
