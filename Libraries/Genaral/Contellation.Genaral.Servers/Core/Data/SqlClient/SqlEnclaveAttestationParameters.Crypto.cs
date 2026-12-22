using System.Security.Cryptography;

namespace Core.Data.SqlClient
{
    internal class SqlEnclaveAttestationParameters
    {
        private readonly byte[] _input;

        internal SqlEnclaveAttestationParameters(int protocol, byte[] input, ECDiffieHellman clientDiffieHellmanKey)
        {
            if (input == null)
            {
                throw SQL.NullArgumentInConstructorInternal(nameof(input), nameof(SqlEnclaveAttestationParameters));
            }
            if (clientDiffieHellmanKey == null)
            {
                throw SQL.NullArgumentInConstructorInternal(nameof(clientDiffieHellmanKey), nameof(SqlEnclaveAttestationParameters));
            }

            _input = input;
            Protocol = protocol;
            ClientDiffieHellmanKey = clientDiffieHellmanKey;
        }

        internal int Protocol { get; private set; }

        internal ECDiffieHellman ClientDiffieHellmanKey { get; private set; }

        internal byte[] GetInput()
        {
            if (_input == null)
            {
                return null;
            }

            byte[] output = new byte[_input.Length];
            Buffer.BlockCopy(_input, 0, output, 0, _input.Length);
            return output;
        }
    }
}
