// Thêm mới: Điểm vào chính của ứng dụng MacCatalyst.
using UIKit;

namespace Contellation.Mobile
{
    /// <summary>
    /// Điểm vào chính của Contellation.Mobile trên MacCatalyst.
    /// </summary>
    public class Program
    {
        private static void Main(string[] args)
        {
            // Khởi động vòng lặp UIKit với đại diện ứng dụng MAUI.
            UIApplication.Main(args, null, typeof(AppDelegate));
        }
    }
}
