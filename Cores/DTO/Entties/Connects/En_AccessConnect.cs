using Contellation.General;
using DTO.Interfaces.Connects;

namespace DTO.Entties.Connects
{
    public class En_AccessConnect : OnChanged, In_AccessConnect
    {
        /// <summary>
        /// Định danh
        /// </summary>
        private string _IdApp = "IDAPP";
        public string IdApp
        {
            get { return _IdApp; }
            set { _IdApp = value; OnPropertyChanged(nameof(IdApp)); }
        }

        /// <summary>
        /// Tên ứng dụng
        /// </summary>
        //private string _AppName = string.Empty;
        private string _AppName = "Test App";
        public string AppName
        {
            get { return _AppName; }
            set { _AppName = value; OnPropertyChanged(nameof(AppName)); }
        }

        /// <summary>
        /// Mặc định kết nối
        /// </summary>
        private bool _DefaultConnect = false;
        public bool DefaultConnect
        {
            get { return _DefaultConnect; }
            set { _DefaultConnect = value; OnPropertyChanged(nameof(DefaultConnect)); }
        }

        private string _Special = string.Empty;
        public string Special
        {
            get { return _Special; }
            set { _Special = value; OnPropertyChanged(nameof(Special)); }
        }

        private In_ServerAccess _ServerAccess = new En_ServerAccess();
        public In_ServerAccess ServerAccess
        {
            get { return _ServerAccess; }
            set { _ServerAccess = value; OnPropertyChanged(nameof(ServerAccess)); }
        }

    }
}
