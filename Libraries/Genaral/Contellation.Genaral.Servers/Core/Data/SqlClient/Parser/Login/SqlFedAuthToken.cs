#nullable enable

using System.Text;

namespace Core.Data.SqlClient.Parser.Login
{
    internal sealed class SqlFedAuthToken
    {
        internal SqlFedAuthToken(byte[] accessToken, long expirationFileTime)
        {
            AccessToken = accessToken;
            DataLen = (uint)AccessToken.Length;
            ExpirationFileTime = expirationFileTime;
        }

        /// <summary>
        /// Convert from a SqlAuthenticationToken.
        /// </summary>
        internal SqlFedAuthToken(SqlAuthenticationToken token)
        {
            AccessToken = Encoding.Unicode.GetBytes(token.AccessToken);
            DataLen = (uint)AccessToken.Length;
            ExpirationFileTime = token.ExpiresOn.ToFileTime();
        }

        internal byte[] AccessToken { get; }

        internal uint DataLen { get; }

        internal long ExpirationFileTime { get; }
    }
}
