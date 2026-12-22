using Contellation.General.Event.Server;
using System.Reflection;

namespace Core.Data.SqlClient
{
    internal static class AzureExtensionLoader
    {
        internal const string AssemblyName = "Core.Data.SqlClient.Extensions.Azure";

        private static readonly byte[] s_publicKeyToken = [0x23, 0xec, 0x7f, 0xc2, 0xd6, 0xea, 0xa4, 0xa5];

        internal static Assembly? Load(string caller)
        {
            try
            {
                return LoadCore(caller);
            }
            catch (Exception ex)
            when (ex is FileNotFoundException or FileLoadException or BadImageFormatException)
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "{0}: Azure extension assembly={1} not found or not loadable; {2}: {3}",
                    caller,
                    AssemblyName,
                    ex.GetType().Name,
                    ex.Message);
                return null;
            }
        }

        private static Assembly? LoadCore(string caller)
        {
#if STRONG_NAME_SIGNING

            SqlClientEventSource.Log.TryTraceEvent(
                "{0}: Attempting to load Azure extension assembly={1} with " +
                "expected public key token={2}",
                caller,
                AssemblyName,
                BitConverter.ToString(s_publicKeyToken).Replace("-", ""));

            var qualifiedName = new AssemblyName(AssemblyName);
            qualifiedName.SetPublicKeyToken(s_publicKeyToken);

            var assembly = Assembly.Load(qualifiedName);

#if NET
            if (assembly is not null)
            {
                byte[]? actualToken = assembly.GetName().GetPublicKeyToken();

                if (actualToken is null || !actualToken.AsSpan().SequenceEqual(s_publicKeyToken))
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        "{0}: Azure extension assembly={1} has an " +
                        "unexpected public key token",
                        caller,
                        assembly.GetName());
                    return null;
                }
            }
#endif

#else

            SqlClientEventSource.Log.TryTraceEvent(
                "{0}: Attempting to load Azure extension assembly={1} without " +
                "strong name verification; ensure this assembly is from a trusted source",
                caller,
                AssemblyName);

            var assembly = Assembly.Load(AssemblyName);

#endif

            if (assembly is null)
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "{0}: Azure extension assembly={1} not found",
                    caller,
                    AssemblyName);
                return null;
            }

            return assembly;
        }
    }
}
