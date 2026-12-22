namespace Contellation.Genaral.Enums.Server
{
    internal enum Provider
    {
        HTTP_PROV,
        NP_PROV,
        SESSION_PROV,
        SIGN_PROV,
        SM_PROV,
        SMUX_PROV,
        SSL_PROV,
        TCP_PROV,
        VIA_PROV,

#if NETFRAMEWORK
        CTAIP_PROV,
#endif

        MAX_PROVS,
        INVALID_PROV,
    }
}
