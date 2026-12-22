namespace Contellation.Genaral.Enums.Server
{
    [Flags]
    public enum SqlServerCertificateValidationErrors
    {
        None = 0,

        ServerCertificateMissing = 1,

        HostNameMismatch = 2,

        ChainError = 4,

        PinnedCertificateMismatch = 8,
    }
}
