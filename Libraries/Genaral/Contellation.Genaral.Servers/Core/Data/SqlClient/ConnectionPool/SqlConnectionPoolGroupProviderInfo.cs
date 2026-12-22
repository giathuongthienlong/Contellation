namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class SqlConnectionPoolGroupProviderInfo : DbConnectionPoolGroupProviderInfo
    {
        private string _alias;
        private string _failoverPartner;
        private bool _useFailoverPartner;
#if NETFRAMEWORK
        private PermissionSet _failoverPermissionSet;
#endif

        internal SqlConnectionPoolGroupProviderInfo(SqlConnectionOptions connectionOptions)
        {
            _failoverPartner = connectionOptions.FailoverPartner;

            if (string.IsNullOrEmpty(_failoverPartner))
            {
                _failoverPartner = null;
            }
        }

        internal string FailoverPartner => _failoverPartner;

        internal bool UseFailoverPartner => _useFailoverPartner;

        internal void AliasCheck(string server)
        {
            if (_alias != server)
            {
                lock (this)
                {
                    if (_alias == null)
                    {
                        _alias = server;
                    }
                    else if (_alias != server)
                    {
                        SqlClientEventSource.Log.TryTraceEvent("SqlConnectionPoolGroupProviderInfo.AliasCheck | Info | Alias change detected. Clearing PoolGroup.");
                        base.PoolGroup.Clear();
                        _alias = server;
                    }
                }
            }
        }

        internal void FailoverCheck(bool actualUseFailoverPartner, SqlConnectionOptions userConnectionOptions, string actualFailoverPartner)
        {
            if (UseFailoverPartner != actualUseFailoverPartner)
            {
                SqlClientEventSource.Log.TryTraceEvent("SqlConnectionPoolGroupProviderInfo.FailoverCheck | Info | Failover detected. Failover partner '{0}'. Clearing PoolGroup", actualFailoverPartner);
                base.PoolGroup.Clear();
                _useFailoverPartner = actualUseFailoverPartner;
            }
            if (!_useFailoverPartner && _failoverPartner != actualFailoverPartner)
            {

#if NETFRAMEWORK
                PermissionSet failoverPermissionSet = CreateFailoverPermission(userConnectionOptions, actualFailoverPartner);
#endif
                lock (this)
                {
                    if (_failoverPartner != actualFailoverPartner)
                    {
                        _failoverPartner = actualFailoverPartner;
#if NETFRAMEWORK
                        _failoverPermissionSet = failoverPermissionSet;
#endif
                    }
                }
            }
        }

#if NETFRAMEWORK
        private PermissionSet CreateFailoverPermission(SqlConnectionOptions userConnectionOptions, string actualFailoverPartner)
        {
            string keywordToReplace;


            if (userConnectionOptions.TryGetParsetableValue(DbConnectionStringKeywords.FailoverPartner, out string failoverPartnerValue) &&
                failoverPartnerValue == null)
            {
                keywordToReplace = DbConnectionStringKeywords.DataSource;
            }
            else
            {
                keywordToReplace = DbConnectionStringKeywords.FailoverPartner;
            }

            string failoverConnectionString = userConnectionOptions.ExpandKeyword(keywordToReplace, actualFailoverPartner);
            return (new SqlConnectionOptions(failoverConnectionString)).CreatePermissionSet();
        }

        internal void FailoverPermissionDemand()
        {
            if (_useFailoverPartner)
            {
                PermissionSet failoverPermissionSet = _failoverPermissionSet;
                if (failoverPermissionSet != null)
                {
                    failoverPermissionSet.Demand();
                }
            }
        }
#endif
    }
}
