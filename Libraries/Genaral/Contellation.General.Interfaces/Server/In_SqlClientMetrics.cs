namespace Contellation.General.Interfaces.Server
{
    internal interface In_SqlClientMetrics
    {
        void HardConnectRequest();

        void HardDisconnectRequest();

        void SoftConnectRequest();

        void SoftDisconnectRequest();

        void EnterNonPooledConnection();

        void ExitNonPooledConnection();

        void EnterPooledConnection();

        void ExitPooledConnection();

        void EnterActiveConnectionPoolGroup();

        void ExitActiveConnectionPoolGroup();

        void EnterInactiveConnectionPoolGroup();

        void ExitInactiveConnectionPoolGroup();

        void EnterActiveConnectionPool();

        void ExitActiveConnectionPool();

        void EnterInactiveConnectionPool();

        void ExitInactiveConnectionPool();

        void EnterActiveConnection();

        void ExitActiveConnection();

        void EnterFreeConnection();

        void ExitFreeConnection();

        void EnterStasisConnection();

        void ExitStasisConnection();

        void ReclaimedConnectionRequest();
    }
}
