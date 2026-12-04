using Contellation.Genaral.Heplers;
using Contellation.Genaral.Https;
using Contellation.Genaral.Servers;
using Contellation.General;
using Contellation.General.Interfaces.Config;
using Contellation.General.Interfaces.Https;
using Contellation.General.Interfaces.QRCoder;
using Contellation.Genaral.QRCoder;
using Microsoft.Extensions.DependencyInjection;

namespace Contellation.Genaral
{
    /// <summary>
    /// Provides extension methods for configuring general application services.
    /// </summary>
    public static class GeneralService
    {
        /// <summary>
        ///Adds application services to the specified service collection.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_Connect, Connect>();
            services.AddSingleton<In_HttpConnect, HttpConnect>();
            services.AddSingleton<In_QRCode, QRCodeService>();
            services.AddSingleton<In_XML, XML>();
        }
    }
}
