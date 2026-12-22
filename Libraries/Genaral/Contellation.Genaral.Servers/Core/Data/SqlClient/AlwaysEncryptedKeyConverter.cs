using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Core.Data.SqlClient
{
    internal sealed partial class KeyConverter
    {
        private readonly struct KeyBlobMagicNumber
        {
            internal static readonly byte[] ECDHPublicP384 = new byte[] { 0x45, 0x43, 0x4b, 0x33 };
        }
      
        private readonly struct ECCPublicKeyBlob
        {
            internal const int Size = 104;
            internal const int HeaderSize = 8;
            internal const int KeySize = (Size - HeaderSize) / 2;
        }

        internal static byte[] GetECDiffieHellmanPublicKeyBlob(ECDiffieHellman ecDiffieHellman)
        {
#if NET
            byte[] keyBlob = new byte[ECCPublicKeyBlob.Size];

            Buffer.BlockCopy(KeyBlobMagicNumber.ECDHPublicP384, 0, keyBlob, 0, 4);
            keyBlob[4] = (byte)ECCPublicKeyBlob.KeySize;

            ECPoint ecPoint = ecDiffieHellman.PublicKey.ExportParameters().Q;
            Debug.Assert(ecPoint.X.Length == ECCPublicKeyBlob.KeySize && ecPoint.Y.Length == ECCPublicKeyBlob.KeySize,
               $"ECDH public key was not the expected length. Actual (X): {ecPoint.X.Length}. Actual (Y): {ecPoint.Y.Length} Expected: {ECCPublicKeyBlob.Size}");
            // Copy x and y coordinates to key blob
            Buffer.BlockCopy(ecPoint.X, 0, keyBlob, ECCPublicKeyBlob.HeaderSize, ECCPublicKeyBlob.KeySize);
            Buffer.BlockCopy(ecPoint.Y, 0, keyBlob, ECCPublicKeyBlob.HeaderSize + ECCPublicKeyBlob.KeySize, ECCPublicKeyBlob.KeySize);
            return keyBlob;
#else
            if (ecDiffieHellman is ECDiffieHellmanCng cng)
            {
                return cng.Key.Export(CngKeyBlobFormat.EccPublicBlob);
            }
            else
            {
                throw new InvalidOperationException();
            }
#endif
        }
        
        private readonly struct RSAPublicKeyBlob
        {
            internal const int Size = 539;
            internal const int HeaderSize = 27;
            internal const int ExponentSize = 3;
            internal const int ModulusSize = Size - HeaderSize;
            internal const int ExponentOffset = HeaderSize - ExponentSize;
            internal const int ModulusOffset = HeaderSize;
        }

        internal static RSA CreateRSAFromPublicKeyBlob(byte[] keyBlob)
        {
#if NET	
            Debug.Assert(keyBlob.Length == RSAPublicKeyBlob.Size, $"RSA public key blob was not the expected length. Actual: {keyBlob.Length}. Expected: {RSAPublicKeyBlob.Size}");

            byte[] exponent = new byte[RSAPublicKeyBlob.ExponentSize];
            byte[] modulus = new byte[RSAPublicKeyBlob.ModulusSize];
            Buffer.BlockCopy(keyBlob, RSAPublicKeyBlob.ExponentOffset, exponent, 0, RSAPublicKeyBlob.ExponentSize);
            Buffer.BlockCopy(keyBlob, RSAPublicKeyBlob.ModulusOffset, modulus, 0, RSAPublicKeyBlob.ModulusSize);
            var rsaParameters = new RSAParameters()
            {
                Exponent = exponent,
                Modulus = modulus
            };
            return RSA.Create(rsaParameters);
#else
            CngKey key = CngKey.Import(keyBlob, CngKeyBlobFormat.GenericPublicBlob);
            return new RSACng(key);
#endif
        }

        internal static ECDiffieHellman CreateECDiffieHellmanFromPublicKeyBlob(byte[] keyBlob)
        {
#if NET
            Debug.Assert(keyBlob.Length == ECCPublicKeyBlob.Size, $"ECC public key blob was not the expected length. Actual: {keyBlob.Length}. Expected: {ECCPublicKeyBlob.Size}");

            byte[] x = new byte[ECCPublicKeyBlob.KeySize];
            byte[] y = new byte[ECCPublicKeyBlob.KeySize];
            Buffer.BlockCopy(keyBlob, ECCPublicKeyBlob.HeaderSize, x, 0, ECCPublicKeyBlob.KeySize);
            Buffer.BlockCopy(keyBlob, ECCPublicKeyBlob.HeaderSize + ECCPublicKeyBlob.KeySize, y, 0, ECCPublicKeyBlob.KeySize);

            var parameters = new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP384,
                Q = new ECPoint
                {
                    X = x,
                    Y = y
                },
            };

            return ECDiffieHellman.Create(parameters);
#else
            CngKey key = CngKey.Import(keyBlob, CngKeyBlobFormat.GenericPublicBlob);
            return new ECDiffieHellmanCng(key);
#endif
        }

        internal static ECDiffieHellman CreateECDiffieHellman(int keySize)
        {
#if NET
            ECDiffieHellman clientDHKey = ECDiffieHellman.Create();
            clientDHKey.KeySize = keySize;
#else
            // Cng sets the key size and hash algorithm at creation time and these
            // parameters are then used later when DeriveKeyMaterial is called
            ECDiffieHellmanCng clientDHKey = new ECDiffieHellmanCng(keySize);
            clientDHKey.KeyDerivationFunction = ECDiffieHellmanKeyDerivationFunction.Hash;
            clientDHKey.HashAlgorithm = CngAlgorithm.Sha256;
#endif
            return clientDHKey;
        }

        internal static byte[] DeriveKey(ECDiffieHellman ecDiffieHellman, ECDiffieHellmanPublicKey publicKey)
        {
#if NET
            return ecDiffieHellman.DeriveKeyFromHash(publicKey, HashAlgorithmName.SHA256);
#else
            if (ecDiffieHellman is ECDiffieHellmanCng cng)
            {
                return cng.DeriveKeyMaterial(publicKey);
            }
            else
            {
                throw new InvalidOperationException();
            }
#endif
        }

        internal static RSA GetRSAFromCertificate(X509Certificate2 certificate)
        {
#if NET
            return certificate.GetRSAPublicKey();
#else
            RSAParameters parameters;
            using (RSA rsaCsp = certificate.GetRSAPublicKey())
            {
                parameters = rsaCsp.ExportParameters(includePrivateParameters: false);
            }
            RSACng rsaCng = new RSACng();
            rsaCng.ImportParameters(parameters);
            return rsaCng;
#endif
        }
    }
}
