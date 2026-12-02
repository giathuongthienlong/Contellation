using DAL.Interfaces.SharedManager;
using DTO.Interfaces.SharedManager;

namespace BLL.Interfaces.SharedManager
{
    public interface IShip_Line
    {
        IList<In_ShipLine?> ShipLines { get; set; }

        void Get(In_ShipLine _value);
    }
}
