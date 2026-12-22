namespace Contellation.Genaral.Enums.Server
{
    internal enum EncryptionOptions
    {
        OFF,
        ON,
        NOT_SUP,
        REQ,
        LOGIN,
        OPTIONS_MASK = 0x3f,

#if NETFRAMEWORK
    CTAIP = 0x40,
    CLIENT_CERT = 0x80,
#endif
    }
}
