using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class DbConnectionPoolAuthenticationContext
    {
        private const int STATUS_LOCKED = 1;

        private const int STATUS_UNLOCKED = 0;

        private readonly byte[] _accessToken;

        private readonly DateTime _expirationTime;

        private int _isUpdateInProgress;

        internal DbConnectionPoolAuthenticationContext(byte[] accessToken, DateTime expirationTime)
        {

            Debug.Assert(accessToken != null && accessToken.Length > 0);
            Debug.Assert(expirationTime > DateTime.MinValue && expirationTime < DateTime.MaxValue);

            _accessToken = accessToken;
            _expirationTime = expirationTime;
            _isUpdateInProgress = STATUS_UNLOCKED;
        }

        internal static DbConnectionPoolAuthenticationContext ChooseAuthenticationContextToUpdate(DbConnectionPoolAuthenticationContext context1, DbConnectionPoolAuthenticationContext context2)
        {

            Debug.Assert(context1 != null, "context1 should not be null.");
            Debug.Assert(context2 != null, "context2 should not be null.");

            return context1.ExpirationTime > context2.ExpirationTime ? context1 : context2;
        }

        internal byte[] AccessToken
        {
            get
            {
                return _accessToken;
            }
        }

        internal DateTime ExpirationTime
        {
            get
            {
                return _expirationTime;
            }
        }

        internal bool LockToUpdate()
        {
            int oldValue = Interlocked.CompareExchange(ref _isUpdateInProgress, STATUS_LOCKED, STATUS_UNLOCKED);
            return (oldValue == STATUS_UNLOCKED);
        }

        internal void ReleaseLockToUpdate()
        {
            int oldValue = Interlocked.CompareExchange(ref _isUpdateInProgress, STATUS_UNLOCKED, STATUS_LOCKED);
            Debug.Assert(oldValue == STATUS_LOCKED);
        }
    }
}
