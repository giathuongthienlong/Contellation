using DAL.Interfaces.SharedManager;

namespace DAL.Interfaces
{
    public interface In_RepositoryAccess
    {
        IShipLine ShipLineService { get; }
    }
}
