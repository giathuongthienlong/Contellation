namespace Contellation.Genaral.Enums.Server
{
#if NETFRAMEWORK
    [System.Serializable]
#endif
    public enum ApplicationIntent
    {
        ReadWrite = 0,

        ReadOnly = 1,
    }
}
