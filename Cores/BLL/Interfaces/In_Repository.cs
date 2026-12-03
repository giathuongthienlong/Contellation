using BLL.Interfaces.SharedManager;

namespace BLL.Interfaces
{
    public interface In_Repository
    {
        IShip_Line ShipLine { get; }
    }
}
