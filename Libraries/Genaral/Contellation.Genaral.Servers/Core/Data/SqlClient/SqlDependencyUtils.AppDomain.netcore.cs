#if NET

namespace Core.Data.SqlClient
{
    partial class SqlDependencyPerAppDomainDispatcher
    {
        partial void SubscribeToAppDomainUnload()
        {
            // If rude abort - we'll leak.  This is acceptable for now.
            AppDomain.CurrentDomain.DomainUnload += new EventHandler(UnloadEventHandler);
        }
    }
}

#endif