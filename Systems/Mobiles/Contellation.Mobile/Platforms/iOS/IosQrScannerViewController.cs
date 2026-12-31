// Thêm mới: Bộ quét mã QR trực tiếp trong ứng dụng trên iOS dùng AVFoundation gốc (không cần NuGet, không cần app ngoài).
#if IOS
using AVFoundation;
using CoreFoundation;
using Foundation;
using UIKit;

namespace Contellation.Mobile.Platforms.iOS
{
    /// <summary>
    /// Màn hình camera quét mã QR thuần iOS dùng <see cref="AVCaptureSession"/> và <see cref="AVCaptureMetadataOutput"/>.
    /// </summary>
    public sealed class IosQrScannerViewController : UIViewController, IAVCaptureMetadataOutputObjectsDelegate
    {
        private readonly Action<string?> _onCompleted;
        private AVCaptureSession? _captureSession;
        private AVCaptureVideoPreviewLayer? _previewLayer;
        private bool _completed;

        public IosQrScannerViewController(Action<string?> onCompleted)
        {
            _onCompleted = onCompleted;
            ModalPresentationStyle = UIModalPresentationStyle.FullScreen;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View!.BackgroundColor = UIColor.Black;

            AVCaptureDevice? videoDevice = AVCaptureDevice.GetDefaultDevice(AVMediaTypes.Video);
            if (videoDevice == null)
            {
                Finish(null);
                return;
            }

            AVCaptureDeviceInput? videoInput = AVCaptureDeviceInput.FromDevice(videoDevice, out NSError? error);
            if (videoInput == null || error != null)
            {
                Finish(null);
                return;
            }

            _captureSession = new AVCaptureSession();
            if (!_captureSession.CanAddInput(videoInput))
            {
                Finish(null);
                return;
            }
            _captureSession.AddInput(videoInput);

            AVCaptureMetadataOutput metadataOutput = new();
            if (!_captureSession.CanAddOutput(metadataOutput))
            {
                Finish(null);
                return;
            }
            _captureSession.AddOutput(metadataOutput);
            metadataOutput.SetDelegate(this, DispatchQueue.MainQueue);
            metadataOutput.MetadataObjectTypes = AVMetadataObjectType.QRCode;

            _previewLayer = new AVCaptureVideoPreviewLayer(_captureSession)
            {
                Frame = View.Layer.Bounds,
                VideoGravity = AVLayerVideoGravity.ResizeAspectFill
            };
            View.Layer.AddSublayer(_previewLayer);

            UIButton cancelBtn = new(UIButtonType.System)
            {
                Frame = new CoreGraphics.CGRect(20, 56, 90, 40),
                BackgroundColor = UIColor.FromRGBA(0, 0, 0, 160)
            };
            cancelBtn.SetTitle("Đóng", UIControlState.Normal);
            cancelBtn.SetTitleColor(UIColor.White, UIControlState.Normal);
            cancelBtn.Layer.CornerRadius = 8;
            cancelBtn.TouchUpInside += (_, _) => Finish(null);
            View.AddSubview(cancelBtn);

            _captureSession.StartRunning();
        }

        [Export("captureOutput:didOutputMetadataObjects:fromConnection:")]
        public void DidOutputMetadataObjects(AVCaptureMetadataOutput captureOutput, AVMetadataObject[] metadataObjects, AVCaptureConnection connection)
        {
            if (_completed || metadataObjects.Length == 0)
            {
                return;
            }

            if (metadataObjects[0] is AVMetadataMachineReadableCodeObject readable && !string.IsNullOrWhiteSpace(readable.StringValue))
            {
                Finish(readable.StringValue);
            }
        }

        private void Finish(string? value)
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            _captureSession?.StopRunning();
            DismissViewController(true, () => _onCompleted(value));
        }
    }
}
#endif
