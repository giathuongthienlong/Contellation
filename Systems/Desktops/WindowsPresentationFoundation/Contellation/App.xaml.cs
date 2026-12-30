// Thay đổi: Khởi tạo DI cho ứng dụng WPF gọi Contellation.API qua HTTP (không phụ thuộc kết nối DB cục bộ), đồng thời áp dụng chủ đề Sáng/Tối đã lưu trước khi mở MainWindow.
using Contellation.Custom.Enums.Control;
// Sửa: bỏ dòng using Contellation.Custom.Themes bị lặp (cảnh báo CS0105).
using Contellation.Custom.Themes;
using Contellation.Genaral;
using DTO.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using Systems.Services;
using Systems.ViewModels.Models;
using Systems.ViewModels.Services;

namespace Contellation
{
    /// <summary>
    /// Điểm khởi chạy ứng dụng WPF Desktop Contellation HRM.
    /// </summary>
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Áp dụng chủ đề Sáng/Tối đã lưu từ phiên trước thông qua ThemeManager của Contellation.Custom.
            En_LoginPreference pref = HrmPreferenceStore.Load();
            ThemeManager.Apply(pref.IsDarkTheme ? ApplicationTheme.Dark : ApplicationTheme.Light);

            var services = new ServiceCollection();
            GeneralService.ConfigureServices(services);
            EntityService.ConfigureServices(services);
            SystemService.ConfigureServices(services);
            services.AddSingleton<MainWindow>();

            Services = services.BuildServiceProvider();

            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
    }
}
