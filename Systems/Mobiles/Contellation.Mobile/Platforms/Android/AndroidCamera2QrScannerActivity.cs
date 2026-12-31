// Thêm mới: Activity quét mã QR toàn màn hình dùng Android Camera2 (YUV_420_888) và bộ giải mã QR thuần C# nội bộ, không dùng thư viện ngoài.
#if ANDROID
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Hardware.Camera2;
using Android.Hardware.Camera2.Params;
using Android.Media;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Contellation.Genaral.QRCoder.QRDecoder;
using Java.Nio;

namespace Contellation.Mobile.Platforms.Android
{
    /// <summary>
    /// Màn hình camera toàn màn hình đọc mã QR trực tiếp trong ứng dụng bằng Camera2 + ImageReader (YUV_420_888),
    /// có nút bật/tắt đèn pin (torch), nút hủy và xử lý quyền CAMERA tại thời điểm chạy.
    /// </summary>
    [Activity(
        Label = "Quét mã QR",
        Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
        ScreenOrientation = ScreenOrientation.Portrait)]
    public sealed class AndroidCamera2QrScannerActivity : Activity, TextureView.ISurfaceTextureListener, ImageReader.IOnImageAvailableListener
    {
        public const string ExtraQrResult = "CONTELLATION_QR_RESULT";
        public const string ExtraPermissionDenied = "CONTELLATION_CAMERA_DENIED";
        private const int CameraPermissionRequestCode = 3902;
        private const long DecodeThrottleMs = 180;

        private readonly In_QrDecoder _decoder = new QrCodeDecoder();
        private TextureView? _textureView;
        private global::Android.Widget.Button? _torchButton;
        private CameraDevice? _cameraDevice;
        private CameraCaptureSession? _captureSession;
        private CaptureRequest.Builder? _previewBuilder;
        private ImageReader? _imageReader;
        private HandlerThread? _backgroundThread;
        private Handler? _backgroundHandler;

        private string? _cameraId;
        private bool _hasFlash;
        private bool _torchEnabled;
        private int _isDecoding;
        private int _resultDelivered;
        private long _lastDecodeTickMs;
        private byte[] _yBuffer = Array.Empty<byte>();

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            FrameLayout root = new(this)
            {
                LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };

            _textureView = new TextureView(this)
            {
                LayoutParameters = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };
            root.AddView(_textureView);

            AndroidQrViewfinderOverlay overlay = new(this)
            {
                LayoutParameters = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };
            root.AddView(overlay);

            // Thanh nút điều khiển phía dưới: Đèn pin & Hủy.
            float density = Resources?.DisplayMetrics?.Density ?? 2f;
            LinearLayout controls = new(this)
            {
                Orientation = global::Android.Widget.Orientation.Horizontal
            };
            controls.SetGravity(GravityFlags.Center);
            int pad = (int)(16 * density);
            controls.SetPadding(pad, pad, pad, (int)(32 * density));

            FrameLayout.LayoutParams barParams = new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent)
            {
                Gravity = GravityFlags.Bottom
            };

            _torchButton = CreateActionButton("Bật đèn pin", global::Android.Graphics.Color.Argb(210, 45, 45, 45), density);
            _torchButton.Click += (_, _) => ToggleTorch();

            global::Android.Widget.Button cancelButton = CreateActionButton("Hủy", global::Android.Graphics.Color.Rgb(255, 107, 107), density);
            cancelButton.Click += (_, _) => FinishCanceled(permissionDenied: false);

            LinearLayout.LayoutParams btnParams = new(0, ViewGroup.LayoutParams.WrapContent, 1f);
            btnParams.SetMargins((int)(8 * density), 0, (int)(8 * density), 0);
            controls.AddView(_torchButton, btnParams);
            controls.AddView(cancelButton, btnParams);

            root.AddView(controls, barParams);
            SetContentView(root);
        }

        private global::Android.Widget.Button CreateActionButton(string text, global::Android.Graphics.Color bgColor, float density)
        {
            global::Android.Widget.Button btn = new(this)
            {
                Text = text,
                TextSize = 15f
            };
            btn.SetTextColor(global::Android.Graphics.Color.White);
            btn.SetBackgroundColor(bgColor);
            int vPad = (int)(12 * density);
            btn.SetPadding(vPad, vPad, vPad, vPad);
            return btn;
        }

        protected override void OnResume()
        {
            base.OnResume();
            StartBackgroundThread();

            if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.Camera) != Permission.Granted)
            {
                ActivityCompat.RequestPermissions(this, new[] { Manifest.Permission.Camera }, CameraPermissionRequestCode);
                return;
            }

            StartCameraWhenReady();
        }

        protected override void OnPause()
        {
            CloseCamera();
            StopBackgroundThread();
            base.OnPause();
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            if (requestCode != CameraPermissionRequestCode)
            {
                return;
            }

            if (grantResults.Length > 0 && grantResults[0] == Permission.Granted)
            {
                StartCameraWhenReady();
            }
            else
            {
                Toast.MakeText(this, "Bạn cần cấp quyền Camera để quét mã QR.", ToastLength.Long)?.Show();
                FinishCanceled(permissionDenied: true);
            }
        }

        private void StartCameraWhenReady()
        {
            if (_textureView == null)
            {
                return;
            }

            if (_textureView.IsAvailable)
            {
                OpenBackCamera();
            }
            else
            {
                _textureView.SurfaceTextureListener = this;
            }
        }

        public void OnSurfaceTextureAvailable(SurfaceTexture surface, int width, int height)
            => OpenBackCamera();

        public bool OnSurfaceTextureDestroyed(SurfaceTexture surface) => true;
        public void OnSurfaceTextureSizeChanged(SurfaceTexture surface, int width, int height) { }
        public void OnSurfaceTextureUpdated(SurfaceTexture surface) { }

        private void OpenBackCamera()
        {
            try
            {
                CameraManager? manager = GetSystemService(CameraService) as CameraManager;
                if (manager == null)
                {
                    Toast.MakeText(this, "Thiết bị không hỗ trợ dịch vụ Camera2.", ToastLength.Long)?.Show();
                    FinishCanceled(permissionDenied: false);
                    return;
                }

                string[] ids = manager.GetCameraIdList();
                foreach (string id in ids)
                {
                    CameraCharacteristics chars = manager.GetCameraCharacteristics(id);
                    Java.Lang.Integer? facing = chars.Get(CameraCharacteristics.LensFacing) as Java.Lang.Integer;
                    if (facing != null && facing.IntValue() == (int)LensFacing.Back)
                    {
                        _cameraId = id;
                        Java.Lang.Boolean? flash = chars.Get(CameraCharacteristics.FlashInfoAvailable) as Java.Lang.Boolean;
                        _hasFlash = flash?.BooleanValue() == true;
                        break;
                    }
                }

                _cameraId ??= ids.FirstOrDefault();
                if (string.IsNullOrEmpty(_cameraId))
                {
                    Toast.MakeText(this, "Không tìm thấy camera trên thiết bị.", ToastLength.Long)?.Show();
                    FinishCanceled(permissionDenied: false);
                    return;
                }

                if (_torchButton != null)
                {
                    _torchButton.Visibility = _hasFlash ? ViewStates.Visible : ViewStates.Gone;
                }

                CameraCharacteristics selectedChars = manager.GetCameraCharacteristics(_cameraId);
                StreamConfigurationMap? map = selectedChars.Get(CameraCharacteristics.ScalerStreamConfigurationMap) as StreamConfigurationMap;
                global::Android.Util.Size analysisSize = ChooseOptimalSize(map?.GetOutputSizes((int)ImageFormatType.Yuv420888), 800, 600);

                _imageReader = ImageReader.NewInstance(analysisSize.Width, analysisSize.Height, ImageFormatType.Yuv420888, maxImages: 2);
                _imageReader.SetOnImageAvailableListener(this, _backgroundHandler);

                manager.OpenCamera(_cameraId, new CameraStateCallback(this), _backgroundHandler);
            }
            catch (Exception ex)
            {
                Toast.MakeText(this, $"Không mở được camera: {ex.Message}", ToastLength.Long)?.Show();
                FinishCanceled(permissionDenied: false);
            }
        }

        private static global::Android.Util.Size ChooseOptimalSize(global::Android.Util.Size[]? sizes, int targetW, int targetH)
        {
            if (sizes == null || sizes.Length == 0)
            {
                return new global::Android.Util.Size(targetW, targetH);
            }

            global::Android.Util.Size best = sizes[0];
            int bestDiff = int.MaxValue;
            foreach (global::Android.Util.Size s in sizes)
            {
                if (s.Width < 320 || s.Height < 240)
                {
                    continue;
                }

                int diff = Math.Abs(s.Width - targetW) + Math.Abs(s.Height - targetH);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = s;
                }
            }

            return best;
        }

        private void CreatePreviewSession(CameraDevice camera)
        {
            _cameraDevice = camera;
            SurfaceTexture? texture = _textureView?.SurfaceTexture;
            if (texture == null || _imageReader == null)
            {
                return;
            }

            Surface previewSurface = new(texture);
            Surface readerSurface = _imageReader.Surface!;

            _previewBuilder = camera.CreateCaptureRequest(CameraTemplate.Preview);
            _previewBuilder.AddTarget(previewSurface);
            _previewBuilder.AddTarget(readerSurface);
            _previewBuilder.Set(CaptureRequest.ControlAfMode!, (int)ControlAFMode.ContinuousPicture);
            _previewBuilder.Set(CaptureRequest.ControlAeMode!, (int)ControlAEMode.On);

#pragma warning disable CA1422 // Dùng CreateCaptureSession danh sách Surface để tương thích Android API 24+.
            camera.CreateCaptureSession(
                new List<Surface> { previewSurface, readerSurface },
                new SessionStateCallback(this),
                _backgroundHandler);
#pragma warning restore CA1422
        }

        private void ApplyRepeatingPreview()
        {
            if (_captureSession == null || _previewBuilder == null)
            {
                return;
            }

            _previewBuilder.Set(CaptureRequest.FlashMode!, _torchEnabled ? (int)FlashMode.Torch : (int)FlashMode.Off);
            _captureSession.SetRepeatingRequest(_previewBuilder.Build(), null, _backgroundHandler);
        }

        private void ToggleTorch()
        {
            if (!_hasFlash || _captureSession == null || _previewBuilder == null)
            {
                return;
            }

            _torchEnabled = !_torchEnabled;
            if (_torchButton != null)
            {
                _torchButton.Text = _torchEnabled ? "Tắt đèn pin" : "Bật đèn pin";
            }

            try
            {
                ApplyRepeatingPreview();
            }
            catch
            {
                // Bỏ qua nếu thiết bị không cho bật đèn pin ở trạng thái hiện tại.
            }
        }

        public void OnImageAvailable(ImageReader? reader)
        {
            if (reader == null)
            {
                return;
            }

            global::Android.Media.Image? image = null;
            try
            {
                image = reader.AcquireLatestImage();
                if (image == null || Volatile.Read(ref _resultDelivered) == 1)
                {
                    return;
                }

                long now = SystemClock.ElapsedRealtime();
                if (now - _lastDecodeTickMs < DecodeThrottleMs)
                {
                    return;
                }

                if (Interlocked.CompareExchange(ref _isDecoding, 1, 0) != 0)
                {
                    return;
                }

                _lastDecodeTickMs = now;

                // Trích xuất kênh Y (độ sáng mức xám) từ định dạng YUV_420_888 để giải mã QR.
                global::Android.Media.Image.Plane[]? planes = image.GetPlanes();
                if (planes == null || planes.Length == 0 || planes[0].Buffer == null)
                {
                    Interlocked.Exchange(ref _isDecoding, 0);
                    return;
                }

                ByteBuffer buffer = planes[0].Buffer!;
                int width = image.Width;
                int height = image.Height;
                int rowStride = planes[0].RowStride;
                int needed = buffer.Remaining();

                if (_yBuffer.Length < needed)
                {
                    _yBuffer = new byte[needed];
                }

                buffer.Get(_yBuffer, 0, needed);

                // Đóng khung hình camera ngay trước khi giải mã để không làm nghẽn pipeline Camera2.
                image.Close();
                image = null;

                En_QrDecodeResult? decoded = _decoder.DecodeGrayscale(_yBuffer, width, height, rowStride);
                if (decoded != null && !string.IsNullOrWhiteSpace(decoded.Text))
                {
                    if (Interlocked.CompareExchange(ref _resultDelivered, 1, 0) == 0)
                    {
                        RunOnUiThread(() =>
                        {
                            Intent data = new();
                            data.PutExtra(ExtraQrResult, decoded.Text);
                            SetResult(Result.Ok, data);
                            Finish();
                        });
                    }
                }
            }
            catch
            {
                // Bỏ qua khung hình lỗi đơn lẻ và tiếp tục quét khung hình tiếp theo.
            }
            finally
            {
                image?.Close();
                Interlocked.Exchange(ref _isDecoding, 0);
            }
        }

        private void FinishCanceled(bool permissionDenied)
        {
            Intent data = new();
            data.PutExtra(ExtraPermissionDenied, permissionDenied);
            SetResult(Result.Canceled, data);
            Finish();
        }

        private void StartBackgroundThread()
        {
            _backgroundThread = new HandlerThread("ContellationQrCameraThread");
            _backgroundThread.Start();
            _backgroundHandler = new Handler(_backgroundThread.Looper!);
        }

        private void StopBackgroundThread()
        {
            try
            {
                _backgroundThread?.QuitSafely();
                _backgroundThread?.Join(500);
            }
            catch
            {
            }
            finally
            {
                _backgroundThread = null;
                _backgroundHandler = null;
            }
        }

        private void CloseCamera()
        {
            try
            {
                _captureSession?.Close();
                _captureSession = null;
                _cameraDevice?.Close();
                _cameraDevice = null;
                _imageReader?.Close();
                _imageReader = null;
            }
            catch
            {
            }
        }

        private sealed class CameraStateCallback : CameraDevice.StateCallback
        {
            private readonly AndroidCamera2QrScannerActivity _owner;
            public CameraStateCallback(AndroidCamera2QrScannerActivity owner) => _owner = owner;

            public override void OnOpened(CameraDevice camera) => _owner.CreatePreviewSession(camera);

            public override void OnDisconnected(CameraDevice camera)
            {
                camera.Close();
                _owner._cameraDevice = null;
            }

            public override void OnError(CameraDevice camera, CameraError error)
            {
                camera.Close();
                _owner._cameraDevice = null;
                _owner.RunOnUiThread(() =>
                {
                    Toast.MakeText(_owner, $"Lỗi Camera2 ({error}).", ToastLength.Short)?.Show();
                    _owner.FinishCanceled(permissionDenied: false);
                });
            }
        }

        private sealed class SessionStateCallback : CameraCaptureSession.StateCallback
        {
            private readonly AndroidCamera2QrScannerActivity _owner;
            public SessionStateCallback(AndroidCamera2QrScannerActivity owner) => _owner = owner;

            public override void OnConfigured(CameraCaptureSession session)
            {
                _owner._captureSession = session;
                _owner.ApplyRepeatingPreview();
            }

            public override void OnConfigureFailed(CameraCaptureSession session)
            {
                _owner.RunOnUiThread(() =>
                {
                    Toast.MakeText(_owner, "Không khởi tạo được phiên xem trước Camera2.", ToastLength.Short)?.Show();
                    _owner.FinishCanceled(permissionDenied: false);
                });
            }
        }
    }
}
#endif
