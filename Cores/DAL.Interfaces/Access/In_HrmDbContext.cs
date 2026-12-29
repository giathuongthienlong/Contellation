using Contellation.Genaral.Servers;

namespace DAL.Interfaces
{
    public interface In_HrmDbContext
    {
        SqlExecute HrmDb { get; }
        SqlExecute UserManagementDb { get; }
    }
}
