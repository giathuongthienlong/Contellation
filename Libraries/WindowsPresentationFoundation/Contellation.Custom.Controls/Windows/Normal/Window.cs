using Contellation.Custom.Controls.Windows;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Helpers;
using Contellation.Custom.Interops;
using Contellation.Custom.Interops.Unsafes;
using Contellation.Custom.Structs;
using System.Collections;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Shell;

namespace Contellation.Custom.Controls
{
    // Sửa: thêm "partial" để tách phần đóng/khay (CloseBehavior, TrayIcon...) sang Window.Tray.cs.
    public partial class Window : System.Windows.Window
    {
        private double _tempNonClientAreaHeight;
        private readonly Thickness _commonPadding;

        private WindowInteropHelper? _interopHelper = null;
        /// <summary>
        /// Gets contains helper for accessing this window handle.
        /// </summary>
        protected WindowInteropHelper InteropHelper
        {
            get => _interopHelper ??= new WindowInteropHelper(this);
        }

        /// <summary>
        /// Gets or sets a value determining corner preference for current <see cref="Window"/>.
        /// </summary>
        public WindowCornerPreference WindowCornerPreference
        {
            get => (WindowCornerPreference)GetValue(WindowCornerPreferenceProperty);
            set => SetValue(WindowCornerPreferenceProperty, value);
        }
        /// <summary>Identifies the <see cref="WindowCornerPreference"/> dependency property.</summary>
        public static readonly DependencyProperty WindowCornerPreferenceProperty = DependencyProperty.Register(
            nameof(WindowCornerPreference), typeof(WindowCornerPreference),
            typeof(Window), new PropertyMetadata(WindowCornerPreference.Round, OnWindowCornerPreferenceChanged)
        );

        /// <summary>
        /// Gets or sets a value determining preferred backdrop type for current <see cref="Window"/>.
        /// </summary>
        public WindowBackdropType WindowBackdropType
        {
            get => (WindowBackdropType)GetValue(WindowBackdropTypeProperty);
            set => SetValue(WindowBackdropTypeProperty, value);
        }
        /// <summary>Identifies the <see cref="WindowBackdropType"/> dependency property.</summary>
        public static readonly DependencyProperty WindowBackdropTypeProperty = DependencyProperty.Register(
            nameof(WindowBackdropType), typeof(WindowBackdropType),
            typeof(Window), new PropertyMetadata(WindowBackdropType.None, OnWindowBackdropTypeChanged)
        );

        /// <summary>
        /// Gets or sets a value indicating whether the default title bar of the window should be hidden to create space for app content.
        /// </summary>
        public bool ExtendsContentIntoTitleBar
        {
            get => (bool)GetValue(ExtendsContentIntoTitleBarProperty);
            set => SetValue(ExtendsContentIntoTitleBarProperty, value);
        }
        /// <summary>Identifies the <see cref="ExtendsContentIntoTitleBar"/> dependency property.</summary>
        public static readonly DependencyProperty ExtendsContentIntoTitleBarProperty =
            DependencyProperty.Register(
                nameof(ExtendsContentIntoTitleBar),
                typeof(bool),
                typeof(Window),
                new PropertyMetadata(false, OnExtendsContentIntoTitleBarChanged)
            );

        /// <summary>
        /// Area Bar Height
        /// </summary>
        public double AreaBarHeight
        {
            get { return (double)GetValue(AreaBarHeightProperty); }
            set { SetValue(AreaBarHeightProperty, value); }
        }
        public static readonly DependencyProperty AreaBarHeightProperty = DependencyProperty.Register(nameof(AreaBarHeight), typeof(double),
            typeof(Window), new PropertyMetadata(22.0));

        /// <summary>
        /// Gets a value indicating whether the current window is maximized.
        /// </summary>
        public bool IsMaximized
        {
            get { return (bool)GetValue(IsMaximizedProperty); }
            internal set { SetValue(IsMaximizedProperty, value); }
        }
        public static readonly DependencyProperty IsMaximizedProperty = DependencyProperty.Register(nameof(IsMaximized), typeof(bool),
            typeof(Window), new PropertyMetadata(false));

        // ===================================================================================================
        // Thêm (yêu cầu mục 3): thanh tiêu đề do người dùng tự cung cấp; không cung cấp thì dùng TitleBar mặc định của thư viện.
        // Trước đây template ui:Window gắn cứng một ui:TitleBar → người dùng không thay được (đặt TitleBar trong Content sẽ thành 2 thanh).
        // Template chỉ hiển thị ActualTitleBar = TitleBar ?? TitleBar mặc định, nên luôn chỉ có MỘT TitleBar được nạp
        // (TitleBar mặc định không bị nạp ẩn → không có hook HWND/hit-test thừa của các nút bị ẩn).
        // ===================================================================================================

        /// <summary>
        /// Thanh tiêu đề tùy chỉnh. Có thể là <see cref="Controls.TitleBar"/> (khuyến nghị: tự xử lý kéo cửa sổ, nút, Snap Layout)
        /// hoặc bất kỳ phần tử giao diện nào. <see langword="null"/> (mặc định) = dùng TitleBar mặc định của thư viện.
        /// Nếu là <see cref="Controls.TitleBar"/> chưa đặt Title/Icon thì tự lấy theo <see cref="System.Windows.Window.Title"/>/<see cref="System.Windows.Window.Icon"/>.
        /// </summary>
        public object? TitleBar
        {
            get => GetValue(TitleBarProperty);
            set => SetValue(TitleBarProperty, value);
        }
        /// <summary>Identifies the <see cref="TitleBar"/> dependency property.</summary>
        public static readonly DependencyProperty TitleBarProperty = DependencyProperty.Register(nameof(TitleBar), typeof(object),
            typeof(Window), new PropertyMetadata(null, (d, _) => ((Window)d).UpdateActualTitleBar()));

        /// <summary>Hiện/ẩn vùng thanh tiêu đề (mặc định <see langword="true"/>).</summary>
        public bool ShowTitleBar
        {
            get => (bool)GetValue(ShowTitleBarProperty);
            set => SetValue(ShowTitleBarProperty, value);
        }
        /// <summary>Identifies the <see cref="ShowTitleBar"/> dependency property.</summary>
        public static readonly DependencyProperty ShowTitleBarProperty = DependencyProperty.Register(nameof(ShowTitleBar), typeof(bool),
            typeof(Window), new PropertyMetadata(true));

        private static readonly DependencyPropertyKey ActualTitleBarPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualTitleBar), typeof(object),
            typeof(Window), new PropertyMetadata(null));
        /// <summary>Identifies the <see cref="ActualTitleBar"/> dependency property.</summary>
        public static readonly DependencyProperty ActualTitleBarProperty = ActualTitleBarPropertyKey.DependencyProperty;
        /// <summary>
        /// Thanh tiêu đề đang hiển thị (chỉ đọc): <see cref="TitleBar"/> nếu có, ngược lại là <see cref="DefaultTitleBar"/>.
        /// Template tùy chỉnh của ui:Window nên hiển thị thuộc tính này (ContentPresenter Content="{TemplateBinding ActualTitleBar}").
        /// </summary>
        public object? ActualTitleBar => GetValue(ActualTitleBarProperty);

        private Controls.TitleBar? _defaultTitleBar;
        private object? _logicalTitleBar;

        /// <summary>
        /// TitleBar mặc định của thư viện (tạo khi cần; Title/Icon gắn theo cửa sổ). Có thể chỉnh trực tiếp,
        /// ví dụ <c>DefaultTitleBar.ShowHelp = true</c>, mà không cần tự tạo TitleBar.
        /// </summary>
        public Controls.TitleBar DefaultTitleBar => _defaultTitleBar ??= CreateDefaultTitleBar();

        private Controls.TitleBar CreateDefaultTitleBar()
        {
            // Giữ nguyên thông số TitleBar mà template cũ gắn cứng (Margin 5,0,0,0, không viền, nền TitleBarBackground).
            var bar = new Controls.TitleBar
            {
                Margin = new Thickness(5, 0, 0, 0),
                BorderThickness = new Thickness(0),
                BorderBrush = Brushes.Transparent
            };
            // Đổi (pt56u - bảng màu chuẩn): khoá cũ TitleBarBackground → C_TitleBarBackgroundBrush (khoá cũ vẫn còn làm alias).
            bar.SetResourceReference(BackgroundProperty, Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.TitleBarBackground));
            BindTitleAndIcon(bar);
            return bar;
        }

        /// <summary>Gắn Title/Icon của TitleBar theo cửa sổ nếu người dùng chưa tự đặt (giá trị cục bộ hoặc binding).</summary>
        private void BindTitleAndIcon(Controls.TitleBar bar)
        {
            if (bar.ReadLocalValue(Controls.TitleBar.TitleProperty) == DependencyProperty.UnsetValue)
            {
                bar.SetBinding(Controls.TitleBar.TitleProperty, new Binding(nameof(Title)) { Source = this });
            }
            if (bar.ReadLocalValue(Controls.TitleBar.IconProperty) == DependencyProperty.UnsetValue)
            {
                bar.SetBinding(Controls.TitleBar.IconProperty, new Binding(nameof(Icon)) { Source = this });
            }
        }

        private void UpdateActualTitleBar()
        {
            object? custom = TitleBar;
            if (custom is Controls.TitleBar customBar) { BindTitleAndIcon(customBar); }

            object effective = custom ?? DefaultTitleBar;

            // Đưa thanh tiêu đề vào cây logic của cửa sổ (giống Header của HeaderedContentControl) để DataContext,
            // tài nguyên và ElementName hoạt động như phần tử bình thường trong cửa sổ.
            if (_logicalTitleBar is not null && !ReferenceEquals(_logicalTitleBar, effective))
            {
                RemoveLogicalChild(_logicalTitleBar);
                _logicalTitleBar = null;
            }
            if (_logicalTitleBar is null && effective is FrameworkElement fe && fe.Parent is null)
            {
                AddLogicalChild(fe);
                _logicalTitleBar = fe;
            }

            SetValue(ActualTitleBarPropertyKey, effective);
        }

        /// <inheritdoc />
        protected override IEnumerator LogicalChildren
        {
            get
            {
                // Thêm thanh tiêu đề vào danh sách con logic (đi kèm AddLogicalChild ở UpdateActualTitleBar).
                var children = new List<object>();
                IEnumerator? baseChildren = base.LogicalChildren;
                while (baseChildren is not null && baseChildren.MoveNext()) { children.Add(baseChildren.Current); }
                if (_logicalTitleBar is not null) { children.Add(_logicalTitleBar); }
                // Thêm: biểu tượng khay (Window.Tray.cs) cũng là con logic của cửa sổ.
                if (_logicalTrayIcon is not null) { children.Add(_logicalTrayIcon); }
                return children.GetEnumerator();
            }
        }

        static Window()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(typeof(Window)));
            //StyleProperty.OverrideMetadata(typeof(Window), new FrameworkPropertyMetadata(ResourceHelper.GetResourceInternal<Style>("WindowCustom")));
        }

        public Window()
        {
            SetResourceReference(StyleProperty, typeof(Window));

            _commonPadding = Padding;

            // Thêm (mục 3): khởi tạo ActualTitleBar = TitleBar mặc định khi người dùng chưa cung cấp TitleBar.
            UpdateActualTitleBar();

            Loaded += (s, e) => OnLoaded(e);
        }

        protected void OnLoaded(RoutedEventArgs args)
        {
            ContentRendered += OnWindowContentRendered;
            if (SizeToContent != SizeToContent.WidthAndHeight) { return; }

            SizeToContent = SizeToContent.Height;
            Dispatcher.BeginInvoke(new Action(() => { SizeToContent = SizeToContent.WidthAndHeight; }));
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            // Thêm: ghi nhớ trạng thái để khôi phục từ khay và xử lý MinimizeToTray (Window.Tray.cs).
            HandleTrayStateChanged();
            if (WindowState == WindowState.Maximized)
            {
                BorderThickness = new Thickness();
                _tempNonClientAreaHeight = AreaBarHeight;
                SetCurrentValue(IsMaximizedProperty, true);
                AreaBarHeight += 8;
            }
            else
            {
                SetCurrentValue(IsMaximizedProperty, false);
                AreaBarHeight = _tempNonClientAreaHeight;
            }
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            SourceInitialized -= OnSourceInitialized;

            if (PresentationSource.FromVisual(this) is HwndSource source)
            {
                source.AddHook(HwndSourceHook);
            }
        }

        /// <inheritdoc />
        protected override void OnSourceInitialized(EventArgs e)
        {
            OnCornerPreferenceChanged(default, WindowCornerPreference);
            OnExtendsContentIntoTitleBarChanged(default, ExtendsContentIntoTitleBar);
            OnBackdropTypeChanged(default, WindowBackdropType);

            base.OnSourceInitialized(e);
        }

        /// <summary>
        /// Private <see cref="WindowCornerPreference"/> property callback.
        /// </summary>
        private static void OnWindowCornerPreferenceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window window)
            {
                return;
            }

            if (e.OldValue == e.NewValue)
            {
                return;
            }

            window.OnCornerPreferenceChanged(
                (WindowCornerPreference)e.OldValue,
                (WindowCornerPreference)e.NewValue
            );
        }

        /// <summary>
        /// This virtual method is called when <see cref="WindowCornerPreference"/> is changed.
        /// </summary>
        protected virtual void OnCornerPreferenceChanged(WindowCornerPreference oldValue, WindowCornerPreference newValue)
        {
            if (InteropHelper.Handle == IntPtr.Zero)
            {
                return;
            }

            _ = UnsafeNativeMethods.ApplyWindowCornerPreference(InteropHelper.Handle, newValue);
        }

        /// <summary>
        /// Private <see cref="WindowBackdropType"/> property callback.
        /// </summary>
        private static void OnWindowBackdropTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window window) { return; }

            if (e.OldValue == e.NewValue) { return; }

            window.OnBackdropTypeChanged((WindowBackdropType)e.OldValue, (WindowBackdropType)e.NewValue);
        }

        /// <summary>
        /// This virtual method is called when <see cref="WindowBackdropType"/> is changed.
        /// </summary>
        protected virtual void OnBackdropTypeChanged(WindowBackdropType oldValue, WindowBackdropType newValue)
        {
            if (InteropHelper.Handle == IntPtr.Zero)
            {
                return;
            }

            if (newValue == WindowBackdropType.None)
            {
                _ = WindowBackdrop.RemoveBackdrop(this);

                return;
            }

            if (!ExtendsContentIntoTitleBar)
            {
                throw new InvalidOperationException($"Cannot apply backdrop effect if {nameof(ExtendsContentIntoTitleBar)} is false.");
            }

            if (WindowBackdrop.IsSupported(newValue) && WindowBackdrop.RemoveBackground(this))
            {
                _ = WindowBackdrop.ApplyBackdrop(this, newValue);
            }
        }

        /// <summary>
        /// Private <see cref="ExtendsContentIntoTitleBar"/> property callback.
        /// </summary>
        private static void OnExtendsContentIntoTitleBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window window) { return; }

            if (e.OldValue == e.NewValue) { return; }

            window.OnExtendsContentIntoTitleBarChanged((bool)e.OldValue, (bool)e.NewValue);
        }

        /// <summary>
        /// This virtual method is called when <see cref="ExtendsContentIntoTitleBar"/> is changed.
        /// </summary>
        protected virtual void OnExtendsContentIntoTitleBarChanged(bool oldValue, bool newValue)
        {
            // AllowsTransparency = true;
            SetCurrentValue(WindowStyleProperty, WindowStyle.SingleBorderWindow);

#if NET40
            var chrome = new WindowChrome
            {
                CornerRadius = new CornerRadius(),
                GlassFrameThickness = new Thickness(-1)
            };
#else
            var chrome = new WindowChrome
            {
                CaptionHeight = AreaBarHeight,
                CornerRadius = new CornerRadius(),// default
                GlassFrameThickness = new Thickness(-1),//or 0, 0, 0, 1
                ResizeBorderThickness = ResizeMode == ResizeMode.NoResize ? default : new Thickness(4),
                UseAeroCaptionButtons = false
            };
#endif
            WindowChrome.SetWindowChrome(this, chrome);

            _ = UnsafeNativeMethods.RemoveWindowTitlebarContents(this);
        }

        /// <summary> 
        /// Listening window hooks after rendering window content to SizeToContent support
        /// </summary>
        private void OnWindowContentRendered(object? sender, EventArgs e)
        {
            if (sender is not Window window) { return; }

            window.ContentRendered -= OnWindowContentRendered;

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) { return; }          // ← guard

            //HwndSource windowSource = HwndSource.FromHwnd(handle) ?? throw new InvalidOperationException("Window source is null");
            HwndSource windowSource = HwndSource.FromHwnd(handle);
            if (windowSource == null) return;

            windowSource.AddHook(HwndSourceHook);
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private IntPtr HwndSourceHook(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam, ref bool handled)
        {
            switch (msg)
            {
                case User32.WM_WINDOWPOSCHANGED:
                    Padding = WindowState == WindowState.Maximized ? WindowHelper.WindowMaximizedPadding : _commonPadding;
                    break;
                case User32.WM_GETMINMAXINFO:
                    WmGetMinMaxInfo(hwnd, lparam);
                    Padding = WindowState == WindowState.Maximized ? WindowHelper.WindowMaximizedPadding : _commonPadding;
                    break;
                case 0x0084:
                    // for fixing #886
                    // https://developercommunity.visualstudio.com/t/overflow-exception-in-windowchrome/167357
                    try
                    {
                        _ = lparam.ToInt32();
                    }
                    catch (OverflowException)
                    {
                        handled = true;
                    }
                    break;
            }

            return IntPtr.Zero;
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private void WmGetMinMaxInfo(IntPtr hwnd, IntPtr lParam)
        {
            var mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO))!;
            var monitor = InteropMethods.MonitorFromWindow(hwnd, 0x00000002);

            if (monitor != IntPtr.Zero && mmi != null)
            {
                APPBARDATA appBarData = default;
                var autoHide = InteropMethods.SHAppBarMessage(4, ref appBarData) != 0;
                if (autoHide)
                {
                    var monitorInfo = default(MONITORINFO);
                    monitorInfo.cbSize = (uint)Marshal.SizeOf(typeof(MONITORINFO));
                    InteropMethods.GetMonitorInfo(monitor, ref monitorInfo);
                    var rcWorkArea = monitorInfo.rcWork;
                    var rcMonitorArea = monitorInfo.rcMonitor;
                    mmi.ptMaxPosition.x = Math.Abs(rcWorkArea.Left - rcMonitorArea.Left);
                    mmi.ptMaxPosition.y = Math.Abs(rcWorkArea.Top - rcMonitorArea.Top);
                    mmi.ptMaxSize.x = Math.Abs(rcWorkArea.Right - rcWorkArea.Left);
                    mmi.ptMaxSize.y = Math.Abs(rcWorkArea.Bottom - rcWorkArea.Top - 1);
                }
            }

            Marshal.StructureToPtr(mmi!, lParam, true);
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private T GetTemplateChild<T>(string name) where T : DependencyObject
        {
            DependencyObject element = GetTemplateChild(name);

            if (element is not T tElement) { throw new InvalidOperationException($"Template part '{name}' is not found or is not of type {typeof(T)}"); }

            return tElement;
        }
    }
}
