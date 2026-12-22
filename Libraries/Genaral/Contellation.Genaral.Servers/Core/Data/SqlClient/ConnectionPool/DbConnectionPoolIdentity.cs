using Contellation.Genaral.Interops.Servers.Windows;
using System.Security.Principal;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed partial class DbConnectionPoolIdentity : IEquatable<DbConnectionPoolIdentity>
    {
        public static readonly DbConnectionPoolIdentity NoIdentity =
            new DbConnectionPoolIdentity(sidString: string.Empty, isRestricted: false, isNetwork: true, authenticationId: 0);

        private static DbConnectionPoolIdentity s_lastIdentity = null;

        private readonly string _sidString;
        private readonly bool _isRestricted;
        private readonly bool _isNetwork;
        private readonly long _authenticationId;
        private readonly int _hashCode;

        internal DbConnectionPoolIdentity(string sidString, bool isRestricted, bool isNetwork, long authenticationId)
        {
            _sidString = sidString;
            _isRestricted = isRestricted;
            _isNetwork = isNetwork;
            _authenticationId = authenticationId;
            _hashCode = (sidString, isRestricted, isNetwork, authenticationId).GetHashCode();
        }

        internal bool IsRestricted
        {
            get { return _isRestricted; }
        }

        public override bool Equals(object value) =>
            value is DbConnectionPoolIdentity identity && Equals(identity);

        public bool Equals(DbConnectionPoolIdentity value)
        {
            bool result = ReferenceEquals(this, value);
            if (!result && value is not null)
            {
                result = Equals(value._sidString, value._isRestricted, value._isNetwork, value._authenticationId);
            }

            return result;
        }

        public override int GetHashCode()
        {
            return _hashCode;
        }

        private bool Equals(string sidString, bool isRestricted, bool isNetwork, long authenticationId) =>
            _sidString == sidString &&
            _isRestricted == isRestricted &&
            _isNetwork == isNetwork &&
            _authenticationId == authenticationId;

        internal static DbConnectionPoolIdentity GetCurrent()
        {
            return OsConstants.IsWindows ? GetCurrentWindows() : GetCurrentManaged();
        }

#if NETFRAMEWORK
        internal static WindowsIdentity GetCurrentWindowsIdentity() =>
            WindowsIdentity.GetCurrent();
#endif

        private static DbConnectionPoolIdentity GetCurrentManaged()
        {
            string domainString = Environment.UserDomainName;
            string sidString = string.IsNullOrWhiteSpace(domainString)
                ? Environment.UserName
                : $@"{domainString}\{Environment.UserName}";

            var lastIdentity = s_lastIdentity;

            DbConnectionPoolIdentity current = lastIdentity != null &&
                                               lastIdentity.Equals(sidString, isRestricted: false, isNetwork: false, authenticationId: 0)
                ? lastIdentity
                : new DbConnectionPoolIdentity(sidString, isRestricted: false, isNetwork: false, authenticationId: 0);

            s_lastIdentity = current;
            return current;
        }

        private static DbConnectionPoolIdentity GetCurrentWindows()
        {
            DbConnectionPoolIdentity current;
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                SecurityIdentifier user = identity.User;
                bool isNetwork = user.IsWellKnown(WellKnownSidType.NetworkSid);
                string sidString = user.Value;

                long authenticationId = Advapi32.GetAuthenticationId(identity.AccessToken);
                bool isRestricted = Advapi32.GetIsTokenRestricted(identity.AccessToken);

                var lastIdentity = s_lastIdentity;
                if (lastIdentity != null &&
                    lastIdentity.Equals(sidString, isRestricted, isNetwork, authenticationId))
                {
                    current = lastIdentity;
                }
                else
                {
                    current = new DbConnectionPoolIdentity(sidString, isRestricted, isNetwork, authenticationId);
                }
            }
            s_lastIdentity = current;
            return current;
        }
    }
}
