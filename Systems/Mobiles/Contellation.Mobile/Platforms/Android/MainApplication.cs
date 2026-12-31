// Thêm mới: Điểm khởi chạy Application của Android cho Contellation.Mobile.
using Android.App;
using Android.Runtime;

namespace Contellation.Mobile
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
