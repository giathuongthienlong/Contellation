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

            // Thay đổi: Gỡ code kiểm thử kết nối đồng bộ trong hàm khởi tạo (new Connect / TestConnectionWithDetailsAsync().Result);
            // chỉ dựng chuỗi kết nối như trên main — kiểm thử kết nối để chỗ gọi tường minh, không chặn ctor.
            Server.StringConnectSqlServer(valueArray);
        }

        private IShipLine? ShipLine = default(ShipLine);
        public IShipLine ShipLineService => ShipLine ??= new ShipLine(Server);

    }
}
