using DTO.Interfaces.SharedManager;

namespace DAL.Interfaces.SharedManager
{
    public interface IShipLine
    {
        Task<IList<In_ShipLine?>> Get(In_ShipLine value);
    }
}
