using BLL.Interfaces;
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


    }
}
