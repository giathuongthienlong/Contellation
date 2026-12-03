using Contellation.Genaral.Connect.SQLServer;
using Contellation.General;
using DAL.Interfaces.SharedManager;
using DTO.Entties.SharedManager;
using DTO.Interfaces.SharedManager;

namespace DAL.SharedManager
{
    internal class ShipLine : IShipLine
    {
        readonly In_Connect Service;

        public ShipLine(In_Connect _Service) 
        { 
            Service = _Service; 
        }

        public async Task<IList<In_ShipLine?>> Get(In_ShipLine value)
        {
            return await Service.SqlExecute!.GetDataReader<In_ShipLine>(QuerySQLServer.BuildSelect(value),
                () => new En_ShipLine());
        }

    }
}
