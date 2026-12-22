namespace Interop.Common.Sni
{
    internal static class SniErrors
    {
        internal const int ConnTerminated = 2;
        internal const int InvalidParameter = 5;
        internal const int ProtocolNotSupported = 8;
        internal const int ConnTimeout = 11;
        internal const int ConnNotUsable = 19;
        internal const int InvalidConnString = 25;
        internal const int HandshakeFailure = 31;
        internal const int InternalException = 35;
        internal const int ConnOpenFailed = 40;
        internal const int SpnLookup = 44;

        internal const uint MultiSubnetFailoverWithMoreThan64IPs = 47;
        internal const uint MultiSubnetFailoverWithInstanceSpecified = 48;
        internal const uint MultiSubnetFailoverWithNonTcpProtocol = 49;

        internal const uint LocalDBErrorCode = 50;
        internal const int LocalDBNoInstanceName = 51;
        internal const int LocalDBNoInstallation = 52;
        internal const int LocalDBInvalidConfig = 53;
        internal const int LocalDBNoSqlUserInstanceDllPath = 54;
        internal const int LocalDBInvalidSqlUserInstanceDllPath = 55;
        internal const int LocalDBFailedToLoadDll = 56;
        internal const int LocalDBBadRuntime = 57;

        internal const uint MaxErrorValue = 50157;
    }
}
