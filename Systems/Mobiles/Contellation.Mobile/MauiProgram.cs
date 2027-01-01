// Thêm mới: Cấu hình DI container và khởi tạo Contellation.Custom.Maui cho ứng dụng di động.
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Maui.Hosting;
using Contellation.Mobile.Services;
using Contellation.Mobile.ViewModels;
using Contellation.Mobile.Views;

namespace Contellation.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            MauiAppBuilder builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseContellationControls(ApplicationTheme.Light);

            // Dịch vụ dùng chung (Session, HttpConnect API client, Wi-Fi & QR native).
            builder.Services.AddSingleton<MobileSessionStore>();
            builder.Services.AddSingleton<MobileHrmApiClient>();
            builder.Services.AddSingleton<In_WifiInfoService, WifiInfoService>();
            builder.Services.AddSingleton<In_QrScannerService, QrScannerService>();

            // ViewModels & Pages.
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddSingleton<AttendanceViewModel>();
            builder.Services.AddSingleton<ProfileViewModel>();
            builder.Services.AddSingleton<ViolationsRewardsViewModel>();
            builder.Services.AddSingleton<TasksViewModel>();
            // Thêm mới: Đăng ký ViewModel & Page Nhắn tin nội bộ.
            builder.Services.AddSingleton<ChatViewModel>();

            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<AttendancePage>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<ViolationsRewardsPage>();
            builder.Services.AddTransient<TasksPage>();
            builder.Services.AddTransient<ChatPage>();
            builder.Services.AddTransient<AppShell>();

            return builder.Build();
        }
    }
}
