using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Contellation.Genaral.Structs.Servers
{
    internal readonly ref struct ColumnMasterKeyMetadata : IDisposable
    {
        private static readonly HashAlgorithmName s_hashAlgorithm = HashAlgorithmName.SHA256;

#if NET
        [InlineArray(SHA256.HashSizeInBytes)]
        private struct Sha256Hash
        {
            private byte _elementTemplate;
        }

        private readonly Sha256Hash _hash;
#else
    private readonly byte[] _hash;
#endif
        private readonly RSA _rsa;

        public ColumnMasterKeyMetadata(RSA rsa, string masterKeyPath, string providerName, bool allowEnclaveComputations)
        {
            Debug.Assert(masterKeyPath.Length == masterKeyPath.ToLowerInvariant().Length);

            ReadOnlySpan<char> enclaveComputationSpan = (allowEnclaveComputations ? bool.TrueString : bool.FalseString).AsSpan();
            int masterKeyMetadataLength = providerName.Length + masterKeyPath.Length + enclaveComputationSpan.Length;
            int byteCount;

#if NET
            const int CharStackAllocationThreshold = 128;
            const int ByteStackAllocationThreshold = CharStackAllocationThreshold * sizeof(char);

            Span<char> masterKeyMetadata = masterKeyMetadataLength <= CharStackAllocationThreshold
                ? stackalloc char[CharStackAllocationThreshold].Slice(0, masterKeyMetadataLength)
                : new char[masterKeyMetadataLength];
            Span<char> masterKeyMetadataSpan = masterKeyMetadata;
#else
        char[] masterKeyMetadata = new char[masterKeyMetadataLength];
        Span<char> masterKeyMetadataSpan = masterKeyMetadata.AsSpan();
#endif

            providerName.AsSpan().ToLowerInvariant(masterKeyMetadataSpan);
            masterKeyPath.AsSpan().ToLowerInvariant(masterKeyMetadataSpan.Slice(providerName.Length));
            enclaveComputationSpan.ToLowerInvariant(masterKeyMetadataSpan.Slice(providerName.Length + masterKeyPath.Length));
            byteCount = Encoding.Unicode.GetByteCount(masterKeyMetadata);

#if NET
            Span<byte> masterKeyMetadataBytes = byteCount <= ByteStackAllocationThreshold
                ? stackalloc byte[ByteStackAllocationThreshold].Slice(0, byteCount)
                : new byte[byteCount];

            Encoding.Unicode.GetBytes(masterKeyMetadata, masterKeyMetadataBytes);

            // Compute hash
            SHA256.HashData(masterKeyMetadataBytes, _hash);
#else
        byte[] masterKeyMetadataBytes = Encoding.Unicode.GetBytes(masterKeyMetadata);
        using (SHA256 sha256 = SHA256.Create())
        {
            // Compute hash
            sha256.TransformFinalBlock(masterKeyMetadataBytes, 0, masterKeyMetadataBytes.Length);
            _hash = sha256.Hash;
        }
#endif

            _rsa = rsa;
        }

        public byte[] Sign() =>
            _rsa.SignHash(_hash, s_hashAlgorithm, RSASignaturePadding.Pkcs1);

        public bool Verify(byte[] signature) =>
            // CodeQL [SM03799] Required for an external standard: Always Encrypted signs column master key metadata with RSA PKCS#1 v1.5 (https://learn.microsoft.com/en-us/sql/t-sql/statements/create-column-master-key-transact-sql?view=sql-server-ver16)
            _rsa.VerifyHash(_hash, signature, s_hashAlgorithm, RSASignaturePadding.Pkcs1);

        public void Dispose() =>
            _rsa.Dispose();
    }
}
