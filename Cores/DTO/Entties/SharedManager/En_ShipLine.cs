using DTO.Entties.Base;
using DTO.Interfaces.SharedManager;

namespace DTO.Entties.SharedManager
{
    public class En_ShipLine : En_Base, In_ShipLine
    {
        private string _ShipNo = string.Empty;
        public string ShipNo
        {
            get { return _ShipNo; }
            set { _ShipNo = value; OnPropertyChanged(nameof(ShipNo)); }
        }

        private string _DisplayName = string.Empty;
        public string DisplayName
        {
            get { return _DisplayName; }
            set { _DisplayName = value; OnPropertyChanged(nameof(DisplayName)); }
        }

        private string _DisplayNameEN = string.Empty;
        public string DisplayNameEN
        {
            get { return _DisplayNameEN; }
            set { _DisplayNameEN = value; OnPropertyChanged(nameof(DisplayNameEN)); }
        }

        private string _Description = string.Empty;
        public string Description
        {
            get { return _Description; }
            set { _Description = value; OnPropertyChanged(nameof(Description)); }
        }
    }
}
