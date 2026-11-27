using BLL.Interfaces;
using BLL.Wrappers;
using Microsoft.Extensions.DependencyInjection;

namespace BLL.Services
{
    /// <summary>
    /// Provides extension methods for configuring application services.
    /// </summary>
    public static class HandleService
    {
        /// <summary>
        /// Adds application services to the specified service collection.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_Repository, Repository>();
        }


    }
}
