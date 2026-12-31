// Thay đổi: Dùng bộ quét QR Camera2 + giải mã thuần C# nội bộ làm đường dẫn chính trên Android (gỡ bỏ Intent ứng dụng quét ngoài), giữ nhập tay làm dự phòng cuối.
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Triển khai <see cref="In_QrScannerService"/> hoàn toàn nội bộ, không dùng NuGet ngoài và không cần app quét ngoài:
    /// - Trên Android: mở <see cref="Platforms.Android.AndroidCamera2QrScannerActivity"/> (Camera2 YUV_420_888 + QrCodeDecoder thuần C#).
    /// - Trên iOS: mở camera trực tiếp bằng AVFoundation (<c>AVCaptureSession</c> + <c>AVCaptureMetadataOutput</c> QRCode).
    /// - Dự phòng cuối (khi thiết bị không có camera, bị từ chối quyền hoặc người dùng hủy trên trình giả lập): hộp thoại nhập/dán chuỗi QR.
    /// </summary>
    public sealed class QrScannerService : In_QrScannerService
    {
        public async Task<string?> ScanAsync(string promptTitle, string promptMessage, CancellationToken ct = default)
        {
#if IOS
            string? iosResult = await ScanWithIosAvFoundationAsync(ct);
            if (!string.IsNullOrWhiteSpace(iosResult))
            {
                return iosResult.Trim();
            }
#elif ANDROID
            (string? scanned, bool permissionDenied) = await ScanWithAndroidCamera2Async(ct);
            if (!string.IsNullOrWhiteSpace(scanned))
            {
                return scanned.Trim();
            }

            if (permissionDenied)
            {
                Page? alertPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (alertPage != null)
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                        alertPage.DisplayAlertAsync(
                            "Chưa có quyền Camera",
                            "Ứng dụng cần quyền Camera để quét mã QR trực tiếp. Bạn có thể cấp quyền trong Cài đặt hoặc nhập tay mã QR bên dưới.",
                            "Tiếp tục"));
                }
            }
#endif
            // Dự phòng cuối: hộp thoại nhập/dán chuỗi QR cho trường hợp kiểm thử giả lập hoặc khi không dùng được camera.
            Page? hostPage = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (hostPage == null)
            {
                return null;
            }

            string? manual = await MainThread.InvokeOnMainThreadAsync(() =>
                hostPage.DisplayPromptAsync(
                    promptTitle,
                    promptMessage,
                    accept: "Xác nhận",
                    cancel: "Hủy",
                    placeholder: "Dán chuỗi CONTELLATION:... hoặc token QR"));

            return string.IsNullOrWhiteSpace(manual) ? null : manual.Trim();
        }

#if ANDROID
        private static async Task<(string? Result, bool PermissionDenied)> ScanWithAndroidCamera2Async(CancellationToken ct)
        {
            try
            {
                Android.App.Activity? activity = Platform.CurrentActivity;
                if (activity == null)
                {
                    return (null, false);
                }

                TaskCompletionSource<(string?, bool)> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
                void Handler(string? result, bool denied)
                {
                    MainActivity.QrScanCompleted -= Handler;
                    tcs.TrySetResult((result, denied));
                }

                MainActivity.QrScanCompleted += Handler;
                using CancellationTokenRegistration reg = ct.Register(() =>
                {
                    MainActivity.QrScanCompleted -= Handler;
                    tcs.TrySetCanceled(ct);
                });

                Android.Content.Intent intent = new(activity, typeof(Platforms.Android.AndroidCamera2QrScannerActivity));
                MainThread.BeginInvokeOnMainThread(() => activity.StartActivityForResult(intent, MainActivity.QrScanRequestCode));
                return await tcs.Task;
            }
            catch
            {
                return (null, false);
            }
        }
#endif

#if IOS
        private static Task<string?> ScanWithIosAvFoundationAsync(CancellationToken ct)
        {
            TaskCompletionSource<string?> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                UIKit.UIViewController? topVc = Platform.GetCurrentUIViewController();
                if (topVc == null)
                {
                    tcs.TrySetResult(null);
                    return;
                }

                Platforms.iOS.IosQrScannerViewController scannerVc = new(result => tcs.TrySetResult(result));
                using CancellationTokenRegistration reg = ct.Register(() =>
                {
                    MainThread.BeginInvokeOnMainThread(() => scannerVc.DismissViewController(true, null));
                    tcs.TrySetCanceled(ct);
                });
                topVc.PresentViewController(scannerVc, true, null);
            });
            return tcs.Task;
        }
#endif
    }
}
