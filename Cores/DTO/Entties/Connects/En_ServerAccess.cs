using DTO.Interfaces.Connects;

namespace DTO.Entties.Connects
{
    public class En_ServerAccess : En_BaseAccess, In_ServerAccess
    {
        public En_ServerAccess() { }

        private string _Id = string.Empty;
        public string Id
        {
            get
            {
                if (string.IsNullOrEmpty(_Id))
                {
                    _Id = Guid.NewGuid().ToString();
                }
                return _Id;
            }
            set { _Id = value; OnPropertyChanged(nameof(Id)); }
        }

        private string _ServerName = "GIALONG\\GIALONG";
        public string ServerName
        {
            get { return _ServerName; }
            set { _ServerName = value; OnPropertyChanged(nameof(ServerName)); }
        }

        private string _Database = "SharedManager";
        public string Database
        {
            get { return _Database; }
            set { _Database = value; OnPropertyChanged(nameof(Database)); }
        }

        private int _TypeConnect = 0;
        public int TypeConnect
        {
            get { return _TypeConnect; }
            set { _TypeConnect = value; OnPropertyChanged(nameof(TypeConnect)); }
        }

        private int _TypeServer = 0;
        public int TypeServer
        {
            get { return _TypeServer; }
            set { _TypeServer = value; OnPropertyChanged(nameof(TypeServer)); }
        }
    }
}
