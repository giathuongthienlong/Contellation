// Thay đổi: Nhận kết quả quét QR từ Activity Camera2 nội bộ (bỏ hoàn toàn Intent ứng dụng quét ngoài).
using Android.App;
using Android.Content;
using Android.Content.PM;
using Contellation.Mobile.Platforms.Android;

namespace Contellation.Mobile
{
    [Activity(
        Theme = "@style/Maui.SplashTheme",
        MainLauncher = true,
        LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        /// <summary>Mã yêu cầu Activity cho bộ quét mã QR Camera2 nội bộ trên Android.</summary>
        public const int QrScanRequestCode = 3901;

        /// <summary>Sự kiện trả kết quả chuỗi QR và cờ từ chối quyền Camera sau khi Activity quét đóng lại.</summary>
        public static event Action<string?, bool>? QrScanCompleted;

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            if (requestCode == QrScanRequestCode)
            {
                bool denied = data?.GetBooleanExtra(AndroidCamera2QrScannerActivity.ExtraPermissionDenied, false) == true;
                string? scanned = resultCode == Result.Ok
                    ? data?.GetStringExtra(AndroidCamera2QrScannerActivity.ExtraQrResult)
                    : null;
                QrScanCompleted?.Invoke(scanned, denied);
            }
        }
    }
}
