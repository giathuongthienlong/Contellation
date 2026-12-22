using Contellation.Genaral.Enums.Server;

namespace Contellation.General.Extensions.Server
{
    public abstract partial class SqlAuthenticationProvider
    {
        public virtual void BeforeLoad(SqlAuthenticationMethod authenticationMethod) { }

        public virtual void BeforeUnload(SqlAuthenticationMethod authenticationMethod) { }

        public abstract bool IsSupported(SqlAuthenticationMethod authenticationMethod);

        public abstract Task<SqlAuthenticationToken> AcquireTokenAsync(SqlAuthenticationParameters parameters);


        public static SqlAuthenticationProvider? GetProvider(
            SqlAuthenticationMethod authenticationMethod)
        {
            return SqlAuthenticationProviderRegistry.GetProvider(authenticationMethod);
        }

        /// <include file='../doc/SqlAuthenticationProvider.xml' path='docs/members[@name="SqlAuthenticationProvider"]/SetProvider/*'/>
        public static bool SetProvider(
            SqlAuthenticationMethod authenticationMethod,
            SqlAuthenticationProvider provider)
        {
            return SqlAuthenticationProviderRegistry.SetProvider(authenticationMethod, provider);
        }
    }
}
