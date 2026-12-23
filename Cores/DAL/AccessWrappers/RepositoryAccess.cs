using Contellation.Genaral.Servers;
using Contellation.Genaral.Servers.Tds;
using Contellation.General;
using DAL.Interfaces;
using DAL.Interfaces.SharedManager;
using DAL.SharedManager;
using DTO.Interfaces.Connects;

namespace DAL.AccessWrappers
{
    internal class RepositoryAccess : In_RepositoryAccess
    {
        readonly In_Connect Server;
        public RepositoryAccess(In_Connect _server, In_AccessConnect _Access)
        {
            Server = _server;

            string[] valueArray = {
                _Access.ServerAccess.TypeConnect.ToString(),
                _Access.ServerAccess.ServerName.ToString(),
                _Access.ServerAccess.Database.ToString(),
                _Access.ServerAccess.UserName.ToString(),
                _Access.ServerAccess.Password.ToString()
            };

            var a = Server.StringConnectSqlServer(valueArray, _trustServerCertificate: true);

            var connect = new Connect();
            var db = connect.ConnectSqlServer(a);

            var (ok, err) = db.TestConnectionWithDetailsAsync().Result;
        }

        private IShipLine? ShipLine = default(ShipLine);
        public IShipLine ShipLineService => ShipLine ??= new ShipLine(Server);

    }
}
