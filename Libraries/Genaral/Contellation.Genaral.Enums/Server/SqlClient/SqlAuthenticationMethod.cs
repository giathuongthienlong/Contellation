namespace Contellation.Genaral.Enums.Server
{
    public enum SqlAuthenticationMethod : int
    {
        NotSpecified = 0,

        SqlPassword,

        [Obsolete("ActiveDirectoryPassword is deprecated, use a more secure authentication method. See https://aka.ms/SqlClientEntraIDAuthentication for more details.")]
        ActiveDirectoryPassword,

        ActiveDirectoryIntegrated,

        ActiveDirectoryInteractive,

        ActiveDirectoryServicePrincipal,

        ActiveDirectoryDeviceCodeFlow,

        ActiveDirectoryManagedIdentity,

        ActiveDirectoryMSI,

        ActiveDirectoryDefault,

        ActiveDirectoryWorkloadIdentity
    }
}
