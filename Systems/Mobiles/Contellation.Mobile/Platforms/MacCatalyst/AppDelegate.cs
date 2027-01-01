// Thêm mới: Đại diện ứng dụng MacCatalyst để khởi chạy MAUI dùng chung.
using Foundation;

namespace Contellation.Mobile
{
    /// <summary>
    /// Đại diện ứng dụng MacCatalyst của Contellation.Mobile.
    /// </summary>
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        /// <summary>
        /// Tạo ứng dụng MAUI dùng chung giữa các nền tảng.
        /// </summary>
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
