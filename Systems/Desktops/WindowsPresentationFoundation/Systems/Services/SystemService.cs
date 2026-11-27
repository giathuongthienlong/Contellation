using Microsoft.Extensions.DependencyInjection;
using Systems.Interfaces;
using Systems.ViewModels;

namespace Systems.Services
{
    public static class SystemService
    {
        public static void ConfigureServices(this IServiceCollection services)
        {
            //services.AddSingleton<IReportService, ReportService>();
            services.AddSingleton<In_MainViewModel, MainViewModel>();
            //services.AddSingleton<In_Main, Main>();
            //services.AddSingleton<In_AutoSender, AutoSender>();
        }
    }
}
