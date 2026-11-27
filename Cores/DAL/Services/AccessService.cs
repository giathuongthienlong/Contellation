using DAL.AccessWrappers;
using DAL.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DAL.Services
{
    /// <summary>
    /// Provides extension methods for configuring access-related services in the dependency injection container.
    /// </summary>
    public static class AccessService
    {
        /// <summary>
        /// Adds application services to the specified IServiceCollection.
        /// </summary>
        /// <param name="services">The IServiceCollection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_RepositoryAccess, RepositoryAccess>();
        }
    }
}
