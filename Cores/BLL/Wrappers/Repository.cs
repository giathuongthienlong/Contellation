using BLL.Interfaces;
using BLL.Interfaces.SharedManager;
using BLL.SharedManager;
using DAL.Interfaces;

namespace BLL.Wrappers
{
    internal class Repository : In_Repository
    {
        readonly In_RepositoryAccess RepositoryAccess;
        public Repository(In_RepositoryAccess _RepositoryAccess)
        {
            RepositoryAccess = _RepositoryAccess;
        }


        private IShip_Line? _ShipLine = default(Ship_Line);
        public IShip_Line ShipLine => _ShipLine ??= new Ship_Line(RepositoryAccess.ShipLineService);
    }
}
