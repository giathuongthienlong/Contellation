using DTO.Configs;
using DTO.Entties.Connects;
using DTO.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DTO.Services
{
    /// <summary>
    /// Provides extension methods for configuring entity-related services.
    /// </summary>
    public static class EntityService
    {
        /// <summary>
        /// Adds application services to the specified IServiceCollection.
        /// </summary>
        /// <param name="services">The IServiceCollection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_AccessConnect, En_AccessConnect>();
            services.AddSingleton<In_DatabaseOptions, En_DatabaseOptions>();
        }
    }
}
