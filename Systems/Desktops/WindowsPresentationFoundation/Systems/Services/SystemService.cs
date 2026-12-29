// Thay đổi: Đăng ký cấu hình API, bộ lưu phiên JWT, HTTP client thuần BCL, bộ tổng hợp Dashboard và các ViewModel cho màn hình 01.1 & 01.2.
using Microsoft.Extensions.DependencyInjection;
using Systems.Interfaces;
using Systems.ViewModels;
using Systems.ViewModels.Models;
using Systems.ViewModels.Services;

namespace Systems.Services
{
    /// <summary>
    /// Cấu hình DI cho tầng giao diện và dịch vụ HTTP của ứng dụng WPF Desktop.
    /// </summary>
    public static class SystemService
    {
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_HrmApiConfig>(_ => En_HrmApiConfig.LoadFromAppDirectory());
            services.AddSingleton<In_HrmSessionStore, HrmSessionStore>();
            services.AddSingleton<In_HrmApiClient, HrmApiClient>();
            services.AddSingleton<HrmDashboardAggregator>();

            services.AddSingleton<In_LoginViewModel, LoginViewModel>();
            services.AddSingleton<In_DashboardViewModel, DashboardViewModel>();
            services.AddSingleton<In_MainShellViewModel, MainShellViewModel>();
            services.AddSingleton<In_MainViewModel, MainViewModel>();
        }
    }
}
