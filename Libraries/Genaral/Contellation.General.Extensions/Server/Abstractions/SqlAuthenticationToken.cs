using Contellation.General.Exceptions.Server;

namespace Contellation.General.Extensions.Server
{
    public sealed class SqlAuthenticationToken
    {
        public SqlAuthenticationToken(
            string accessToken,
            DateTimeOffset expiresOn)
        {
            if (string.IsNullOrEmpty(accessToken))
            {
                throw new TokenException(AuthenticationStrings.Format("SQL_EmptyAccessToken"));
            }

            AccessToken = accessToken;
            ExpiresOn = expiresOn;
        }

        internal sealed class TokenException : SqlAuthenticationProviderException
        {
            internal TokenException(string message)
            : base(message)
            {
            }
        }

        public string AccessToken { get; }

        public DateTimeOffset ExpiresOn { get; }
    }
}
