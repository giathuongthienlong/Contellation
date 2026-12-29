using DTO.Interfaces;

namespace DTO.Configs
{
    public sealed class En_DatabaseOptions : En_BaseAccess, In_DatabaseOptions
    {
        private string _Server = "localhost";
        public string Server 
        { 
            get{ return _Server; } 
            set{ _Server = value; } 
        }

        private string _HrmDatabase = "HRM";
        public string HrmDatabase
        {
            get { return _HrmDatabase; }
            set { _HrmDatabase = value; }
        }

        private string _UserManagementDatabase = "UserManagement";
        public string UserManagementDatabase
        {
            get { return _UserManagementDatabase; }
            set { _UserManagementDatabase = value; }
        }

        private bool _UseWindowsAuthentication = true;
        public bool UseWindowsAuthentication
        {
            get { return _UseWindowsAuthentication; }
            set { _UseWindowsAuthentication = value; }
        }

        private bool _TrustServerCertificate = true;
        public bool TrustServerCertificate
        {
            get { return _TrustServerCertificate; }
            set { _TrustServerCertificate = value; }
        }

        private bool _Encrypt = true;
        public bool Encrypt
        {
            get { return _Encrypt; }
            set { _Encrypt = value; }
        }

        private int _ConnectTimeoutSeconds = 15;
        public int ConnectTimeoutSeconds
        {
            get { return _ConnectTimeoutSeconds; }
            set { _ConnectTimeoutSeconds = value; }
        }

        private int _CommandTimeoutSeconds = 30;
        public int CommandTimeoutSeconds
        {
            get { return _CommandTimeoutSeconds; }
            set { _CommandTimeoutSeconds = value; }
        }

    }
}
