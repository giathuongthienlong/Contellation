using Contellation.Genaral.Heplers.Server;
using Core.Data.SqlClient;
using System.Data;
using System.Data.Common;

namespace Core.Data.Sql
{
    public sealed partial class SqlDataSourceEnumerator : DbDataSourceEnumerator
    {
        private static readonly Lazy<SqlDataSourceEnumerator> s_singletonInstance =
            new(() => new SqlDataSourceEnumerator());

        private SqlDataSourceEnumerator() : base()
        {
        }

        public static SqlDataSourceEnumerator Instance => s_singletonInstance.Value;

        public override DataTable GetDataSources()
        {
#if NETFRAMEWORK
            return SqlDataSourceEnumeratorNativeHelper.GetDataSources();
#else
            return LocalAppContextSwitches.UseManagedNetworking
                ? SqlDataSourceEnumeratorManagedHelper.GetDataSources()
                : SqlDataSourceEnumeratorNativeHelper.GetDataSources();
#endif
        }
    }
}
