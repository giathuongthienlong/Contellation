using Contellation.Genaral.Connect.SQLServer;
using Contellation.General;
using Contellation.General.Interfaces.Server;

namespace Contellation.Genaral.Connect
{
    public class Connect : OnChanged, In_Connect
    {
        private string _StringConnect = string.Empty;
        public string StringConnect
        {
            get { return _StringConnect; }
            set { SetProperty(ref _StringConnect, value); }
        }

        private In_QuerySQLServer? _Build = new QuerySQLServer();
        public In_QuerySQLServer? Build
        {
            get { return _Build; }
            set { SetProperty(ref _Build, value); }
        }

        private In_SqlExecute? _SqlExecute = default(SqlExecute);
        public In_SqlExecute? SqlExecute
        {
            get { return _SqlExecute; }
            set { SetProperty(ref _SqlExecute, value); }
        }

        public Connect() { }

        public string StringConnectSqlServer(string[] _stringConnect)
        {
            if (_stringConnect[0] == "0" && _stringConnect.Length >= 3)
            {
                StringConnect = $"Server={_stringConnect[1]};Database={_stringConnect[2]};Trusted_Connection = true";
            }
            else if (_stringConnect[0] == "1" && _stringConnect.Length >= 5)
            {
                StringConnect = $"Server={_stringConnect[1]};Database={_stringConnect[2]};User ID={_stringConnect[3]};Password={_stringConnect[4]}";
            }
            else
            {
                StringConnect = "Unable to determine the data connection type.";
            }

            // Initialize the Sql instance after StringConnect is set
            SqlExecute = new SqlExecute(StringConnect);

            return StringConnect ?? string.Empty;
        }
    }
}
