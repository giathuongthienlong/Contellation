using Contellation.Genaral.Enums.Server;

namespace Core.Data.SqlClient
{
    internal class SqlEnclaveSession
    {
        private static readonly string _sessionKeyName = "SessionKey";
        private static readonly string _className = "EnclaveSession";

        private readonly byte[] _sessionKey;

        internal long SessionId { get; }

        internal byte[] GetSessionKey()
        {
            return Clone(_sessionKey);
        }

        private byte[] Clone(byte[] arrayToClone)
        {

            byte[] returnValue = new byte[arrayToClone.Length];

            for (int i = 0; i < arrayToClone.Length; i++)
            {
                returnValue[i] = arrayToClone[i];
            }

            return returnValue;
        }

        internal SqlEnclaveSession(byte[] sessionKey, long sessionId)
        {
            if (sessionKey == null)
            {
                throw SQL.NullArgumentInConstructorInternal(_sessionKeyName, _className);
            }
            if (0 == sessionKey.Length)
            {
                throw SQL.EmptyArgumentInConstructorInternal(_sessionKeyName, _className);
            }

            _sessionKey = sessionKey;
            SessionId = sessionId;
        }
    }

    internal class EnclaveSessionParameters
    {
        internal string ServerName { get; set; }  
        internal string AttestationUrl { get; set; } 
        internal string Database { get; set; }  
        internal SqlConnectionAttestationProtocol AttestationProtocol { get; }

        internal EnclaveSessionParameters(string serverName, string attestationUrl, string database,
            SqlConnectionAttestationProtocol attestationProtocol)
        {
            ServerName = serverName;
            AttestationUrl = attestationUrl;
            Database = database;
            AttestationProtocol = attestationProtocol;
        }
    }
}
