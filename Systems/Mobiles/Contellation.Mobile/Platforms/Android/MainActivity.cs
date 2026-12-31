// Thêm mới: MainActivity Android hỗ trợ nhận kết quả quét mã QR qua Intent native.
using Android.App;
using Android.Content;
using Android.Content.PM;

namespace Contellation.Mobile
{
    [Activity(
        Theme = "@style/Maui.SplashTheme",
        MainLauncher = true,
        LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        /// <summary>Mã yêu cầu Activity cho quét mã QR bằng ứng dụng camera/scanner native trên Android.</summary>
        public const int QrScanRequestCode = 3901;

        /// <summary>Sự kiện trả kết quả chuỗi QR sau khi Activity quét kết thúc.</summary>
        public static event Action<string?>? QrScanCompleted;

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            if (requestCode == QrScanRequestCode)
            {
                string? scanned = resultCode == Result.Ok
                    ? data?.GetStringExtra("SCAN_RESULT") ?? data?.DataString
                    : null;
                QrScanCompleted?.Invoke(scanned);
            }
        }
    }
}
