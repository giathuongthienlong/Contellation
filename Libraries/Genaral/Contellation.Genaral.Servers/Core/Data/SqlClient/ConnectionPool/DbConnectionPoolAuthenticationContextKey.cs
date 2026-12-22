using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class DbConnectionPoolAuthenticationContextKey
    {
        private readonly string _stsAuthority;

        private readonly string _servicePrincipalName;

        private readonly int _hashCode;

        internal string StsAuthority
        {
            get
            {
                return _stsAuthority;
            }
        }

        internal string ServicePrincipalName
        {
            get
            {
                return _servicePrincipalName;
            }
        }

        internal DbConnectionPoolAuthenticationContextKey(string stsAuthority, string servicePrincipalName)
        {
            Debug.Assert(!string.IsNullOrWhiteSpace(stsAuthority));
            Debug.Assert(!string.IsNullOrWhiteSpace(servicePrincipalName));

            _stsAuthority = stsAuthority;
            _servicePrincipalName = servicePrincipalName;

            _hashCode = ComputeHashCode();
        }

        public override bool Equals(object obj)
        {
            if (obj == null)
            {
                return false;
            }

            DbConnectionPoolAuthenticationContextKey otherKey = obj as DbConnectionPoolAuthenticationContextKey;
            if (otherKey == null)
            {
                return false;
            }

            return (String.Equals(StsAuthority, otherKey.StsAuthority, StringComparison.InvariantCultureIgnoreCase)
                && String.Equals(ServicePrincipalName, otherKey.ServicePrincipalName, StringComparison.InvariantCultureIgnoreCase));
        }

        public override int GetHashCode()
        {
            return _hashCode;
        }

        private int ComputeHashCode()
        {
            int hashCode = 33;

            unchecked
            {
                hashCode = (hashCode * 17) + StsAuthority.GetHashCode();
                hashCode = (hashCode * 17) + ServicePrincipalName.GetHashCode();
            }

            return hashCode;
        }
    }
}
