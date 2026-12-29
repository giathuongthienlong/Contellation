namespace DTO.Interfaces
{
    public interface In_DatabaseOptions : In_BaseAccess
    {
        string Server { get; set; }
        string HrmDatabase { get; set; }
        string UserManagementDatabase { get; set; }
        bool UseWindowsAuthentication { get; set; }
        bool TrustServerCertificate { get; set; }
        bool Encrypt { get; set; }
        int ConnectTimeoutSeconds { get; set; }
        int CommandTimeoutSeconds { get; set; }
    }
}
