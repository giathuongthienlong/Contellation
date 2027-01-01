// Thêm mới: Điểm khởi chạy WinUI, dùng lại MauiProgram chung của ứng dụng di động.
namespace Contellation.Mobile.WinUI
{
    /// <summary>
    /// Ứng dụng WinUI khởi tạo và chạy Contellation.Mobile trên Windows.
    /// </summary>
    public partial class App : MauiWinUIApplication
    {
        /// <summary>
        /// Khởi tạo ứng dụng WinUI và nạp tài nguyên XAML.
        /// </summary>
        public App()
        {
            // Khởi tạo các thành phần WinUI do trình biên dịch XAML sinh ra.
            InitializeComponent();
        }

        /// <summary>
        /// Tạo ứng dụng MAUI dùng chung giữa các nền tảng.
        /// </summary>
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
