using BLL.Services;
using Contellation.Genaral;
using Systems.Services;
using DAL.Services;
using DTO.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.Windows;

namespace Contellation
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        protected async override void OnStartup(StartupEventArgs e)
        {
            var services = new ServiceCollection();

            GeneralService.ConfigureServices(services);
            EntityService.ConfigureServices(services);
            AccessService.ConfigureServices(services);
            HandleService.ConfigureServices(services);
            SystemService.ConfigureServices(services);

            services.AddSingleton<MainWindow>();

            Services = services.BuildServiceProvider();

            //// === MỞ WINDOW Ở ĐÂY ===
            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.Show();

            base.OnStartup(e);

        }
    }

}
