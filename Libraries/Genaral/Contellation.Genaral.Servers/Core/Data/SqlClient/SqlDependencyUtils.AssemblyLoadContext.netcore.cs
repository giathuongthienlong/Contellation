#if NET
using System.Reflection;
using System.Runtime.Loader;

namespace Core.Data.SqlClient
{
    partial class SqlDependencyPerAppDomainDispatcher
    {
        partial void SubscribeToAssemblyLoadContextUnload()
        {
            AssemblyLoadContext.GetLoadContext(Assembly.GetExecutingAssembly()).Unloading += SqlDependencyPerAppDomainDispatcher_Unloading;
        }

        private void SqlDependencyPerAppDomainDispatcher_Unloading(AssemblyLoadContext obj)
        {
            UnloadEventHandler(null, EventArgs.Empty);
        }
    }
}

#endif