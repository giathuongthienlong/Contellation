namespace Contellation.Genaral.Enums.Server
{
#if NETFRAMEWORK
    [System.Serializable]
#endif    
    public enum PoolBlockingPeriod
    {
        Auto = 0,         // Blocking period OFF for Azure SQL servers, but ON for all other SQL servers.

        AlwaysBlock = 1,  // Blocking period ON for all SQL servers including Azure SQL servers. 

        NeverBlock = 2,   // Blocking period OFF for all SQL servers including Azure SQL servers.
    }
}
