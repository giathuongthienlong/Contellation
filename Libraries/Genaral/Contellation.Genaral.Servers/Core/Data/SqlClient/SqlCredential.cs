using Core.Data.Common;
using Core.Data.SqlClient.Parser;
using System.Security;

namespace Core.Data.SqlClient
{
    public sealed class SqlCredential
    {
        string _userId;
        SecureString _password;

        public SqlCredential(string userId, SecureString password)
        {
            if (userId == null)
            {
                throw ADP.ArgumentNull(nameof(userId));
            }

            if (userId.Length > TdsEnums.MAXLEN_CLIENTID)
            {
                throw ADP.InvalidArgumentLength(nameof(userId), TdsEnums.MAXLEN_CLIENTID);
            }

            if (password == null)
            {
                throw ADP.ArgumentNull(nameof(password));
            }

            if (password.Length > TdsEnums.MAXLEN_CLIENTSECRET)
            {
                throw ADP.InvalidArgumentLength(nameof(password), TdsEnums.MAXLEN_CLIENTSECRET);
            }

            if (!password.IsReadOnly())
            {
                throw ADP.MustBeReadOnly(nameof(password));
            }

            _userId = userId;
            _password = password;
        }

        public string UserId => _userId;

        public SecureString Password => _password;

    }
}
