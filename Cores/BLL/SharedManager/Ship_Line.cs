using BLL.Interfaces.SharedManager;
using Contellation.General;
using DAL.Interfaces.SharedManager;
using DTO.Entties.SharedManager;
using DTO.Interfaces.SharedManager;

namespace BLL.SharedManager
{
    internal class Ship_Line : OnChanged, IShip_Line
    {
        readonly IShipLine dal;

        public Ship_Line(IShipLine _dal)  { dal = _dal; }

        private IList<In_ShipLine?> _ShipLines = new List<In_ShipLine?>();
        public IList<In_ShipLine?> ShipLines
        {
            get { return _ShipLines; }
            set { _ShipLines = value; OnPropertyChanged(nameof(ShipLines)); }
        }

        private In_ShipLine? _Selected = new En_ShipLine();
        public In_ShipLine? Selected
        {
            get { return _Selected; }
            set { _Selected = value; OnPropertyChanged(nameof(ShipLines)); }
        }

        public async void Get(In_ShipLine _value)
        {
            ShipLines.Clear();
            ShipLines = await dal.Get(_value);
        }

        public async void Add(In_ShipLine _value)
        {
        }

        public async void Edit(In_ShipLine _value)
        {
        }

        public async void Delete(In_ShipLine _value)
        {
        }
    }
}
