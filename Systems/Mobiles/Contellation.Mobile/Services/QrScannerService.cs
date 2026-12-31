// Thêm mới: Triển khai quét mã QR thuần API nền tảng (iOS dùng AVFoundation trong ứng dụng, Android dự phòng Intent + hộp thoại nhập tay), không dùng NuGet bên ngoài.
namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Triển khai <see cref="In_QrScannerService"/> không phụ thuộc NuGet ngoài:
    /// - Trên iOS: mở camera trực tiếp trong ứng dụng bằng AVFoundation (<c>AVCaptureSession</c> + <c>AVCaptureMetadataOutput</c> QRCode).
    /// - Trên Android: AOSP không có bộ giải mã QR sẵn trong SDK gốc nên ưu tiên gọi Intent quét mã nếu máy có cài ứng dụng hỗ trợ,
    ///   đồng thời luôn có hộp thoại nhập/dán chuỗi QR dự phòng để hoạt động trên mọi thiết bị và trình giả lập.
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
            // Dự phòng 1 trên Android: gọi Intent quét QR nếu thiết bị đã cài sẵn ứng dụng quét hỗ trợ SCAN_RESULT.
            try
            {
                Android.App.Activity? activity = Platform.CurrentActivity;
                if (activity != null)
                {
                    Android.Content.Intent scanIntent = new("com.google.zxing.client.android.SCAN");
                    scanIntent.PutExtra("SCAN_MODE", "QR_CODE_MODE");

                    if (scanIntent.ResolveActivity(activity.PackageManager!) != null)
                    {
                        TaskCompletionSource<string?> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
                        void Handler(string? result)
                        {
                            MainActivity.QrScanCompleted -= Handler;
                            tcs.TrySetResult(result);
                        }

                        MainActivity.QrScanCompleted += Handler;
                        using CancellationTokenRegistration reg = ct.Register(() =>
                        {
                            MainActivity.QrScanCompleted -= Handler;
                            tcs.TrySetCanceled(ct);
                        });

                        activity.StartActivityForResult(scanIntent, MainActivity.QrScanRequestCode);
                        string? nativeResult = await tcs.Task;
                        if (!string.IsNullOrWhiteSpace(nativeResult))
                        {
                            return nativeResult.Trim();
                        }
                    }
                }
            }
            catch
            {
                // Rơi về hộp thoại nhập/dán mã QR dự phòng bên dưới.
            }
#endif
            // Dự phòng 2 (hoạt động trên mọi nền tảng và trình giả lập không cần app ngoài): hộp thoại nhập/dán chuỗi QR.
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
