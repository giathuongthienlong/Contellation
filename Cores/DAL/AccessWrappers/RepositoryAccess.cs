using Contellation.General;
using DAL.Interfaces;

namespace DAL.AccessWrappers
{
    internal class RepositoryAccess : In_RepositoryAccess
    {
        readonly In_Connect connect;
        public RepositoryAccess(In_Connect _connect)
        {
            connect = _connect;
        }



    }
}
