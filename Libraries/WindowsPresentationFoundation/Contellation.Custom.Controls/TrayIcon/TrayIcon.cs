using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interops;
using System.Collections;
using System.IO;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Thêm mới: biểu tượng khay hệ thống (system tray) viết hoàn toàn trong thư viện:
    /// Shell_NotifyIconW (Interops/Shell32) + một cửa sổ ẩn <see cref="HwndSource"/> để nhận callback, không dùng WinForms NotifyIcon.
    /// <para>
    /// - Dùng kèm <c>ui:Window</c> (thuộc tính <c>Window.TrayIcon</c>, <c>CloseBehavior="HideToTray"</c>, <c>MinimizeToTray</c>):
    ///   cửa sổ tự hiện/ẩn biểu tượng, Open = khôi phục cửa sổ, Exit = thoát thật ứng dụng.
    /// - Dùng độc lập: đặt trong XAML (ví dụ trong Grid) hoặc tạo bằng code; biểu tượng hiện khi <see cref="UIElement.Visibility"/> = Visible.
    /// </para>
    /// Là <see cref="FrameworkElement"/> không có template (không vẽ gì) nên không cần DefaultStyleKey; kế thừa DataContext/tài nguyên qua cây logic.
    /// </summary>
    public class TrayIcon : FrameworkElement, IDisposable
    {
        // ---------------------------------------------------------------------------------------------------
        // Hằng & trạng thái nội bộ
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Thông điệp callback riêng (WM_APP + 1) mà Shell gửi về cửa sổ ẩn.</summary>
        private const int CallbackMessage = 0x8000 + 1;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONUP = 0x0208;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): s_nextId → _nextId, s_taskbarCreatedMessage → _taskbarCreatedMessage. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static int _nextId;
        /// <summary>Explorer khởi động lại sẽ phát "TaskbarCreated" → phải thêm lại biểu tượng.</summary>
        private static readonly uint _taskbarCreatedMessage = User32.RegisterWindowMessageW("TaskbarCreated");

        private readonly int _id = Interlocked.Increment(ref _nextId);
        private HwndSource? _messageWindow;
        private IntPtr _hIcon;
        private bool _isAdded;
        private bool _disposed;
        private bool _updateQueued;
        private ContextMenu? _defaultMenu;
        private object? _logicalMenu;

        // ---------------------------------------------------------------------------------------------------
        // Lệnh & sự kiện
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Lệnh mở/khôi phục cửa sổ (dùng trong ContextMenu tự định nghĩa: Command="{x:Static ui:TrayIcon.OpenCommand}").</summary>
        public static readonly RoutedUICommand OpenCommand = new("Open", nameof(OpenCommand), typeof(TrayIcon));

        /// <summary>Lệnh thoát thật ứng dụng (không ẩn xuống khay).</summary>
        public static readonly RoutedUICommand ExitCommand = new("Exit", nameof(ExitCommand), typeof(TrayIcon));

        public static readonly RoutedEvent TrayLeftClickEvent = EventManager.RegisterRoutedEvent(nameof(TrayLeftClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent TrayRightClickEvent = EventManager.RegisterRoutedEvent(nameof(TrayRightClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent TrayMiddleClickEvent = EventManager.RegisterRoutedEvent(nameof(TrayMiddleClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent TrayDoubleClickEvent = EventManager.RegisterRoutedEvent(nameof(TrayDoubleClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent BalloonClickedEvent = EventManager.RegisterRoutedEvent(nameof(BalloonClicked), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent BalloonClosedEvent = EventManager.RegisterRoutedEvent(nameof(BalloonClosed), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent OpenRequestedEvent = EventManager.RegisterRoutedEvent(nameof(OpenRequested), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));
        public static readonly RoutedEvent ExitRequestedEvent = EventManager.RegisterRoutedEvent(nameof(ExitRequested), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TrayIcon));

        /// <summary>Nhấn chuột trái (một lần) lên biểu tượng.</summary>
        public event RoutedEventHandler TrayLeftClick { add => AddHandler(TrayLeftClickEvent, value); remove => RemoveHandler(TrayLeftClickEvent, value); }
        /// <summary>Nhấn chuột phải (trước khi mở menu).</summary>
        public event RoutedEventHandler TrayRightClick { add => AddHandler(TrayRightClickEvent, value); remove => RemoveHandler(TrayRightClickEvent, value); }
        /// <summary>Nhấn chuột giữa.</summary>
        public event RoutedEventHandler TrayMiddleClick { add => AddHandler(TrayMiddleClickEvent, value); remove => RemoveHandler(TrayMiddleClickEvent, value); }
        /// <summary>Nhấn đúp chuột trái.</summary>
        public event RoutedEventHandler TrayDoubleClick { add => AddHandler(TrayDoubleClickEvent, value); remove => RemoveHandler(TrayDoubleClickEvent, value); }
        /// <summary>Người dùng nhấn vào thông báo balloon.</summary>
        public event RoutedEventHandler BalloonClicked { add => AddHandler(BalloonClickedEvent, value); remove => RemoveHandler(BalloonClickedEvent, value); }
        /// <summary>Thông báo balloon đóng (hết giờ hoặc bị ẩn).</summary>
        public event RoutedEventHandler BalloonClosed { add => AddHandler(BalloonClosedEvent, value); remove => RemoveHandler(BalloonClosedEvent, value); }
        /// <summary>Yêu cầu mở cửa sổ (menu Open, nhấn đúp...). Đặt <c>e.Handled = true</c> để tự xử lý thay hành vi mặc định.</summary>
        public event RoutedEventHandler OpenRequested { add => AddHandler(OpenRequestedEvent, value); remove => RemoveHandler(OpenRequestedEvent, value); }
        /// <summary>Yêu cầu thoát (menu Exit). Đặt <c>e.Handled = true</c> để huỷ/tự xử lý.</summary>
        public event RoutedEventHandler ExitRequested { add => AddHandler(ExitRequestedEvent, value); remove => RemoveHandler(ExitRequestedEvent, value); }

        // ---------------------------------------------------------------------------------------------------
        // Thuộc tính phụ thuộc
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Biểu tượng. <see langword="null"/> = biểu tượng cửa sổ (khi gắn với ui:Window) hoặc biểu tượng file exe.</summary>
        public ImageSource? Icon
        {
            get => (ImageSource?)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(ImageSource), typeof(TrayIcon),
            new PropertyMetadata(null, (d, _) => ((TrayIcon)d).OnIconChanged()));

        /// <summary>Chữ khi rê chuột (tối đa 127 ký tự). <see langword="null"/>/rỗng = tiêu đề cửa sổ.</summary>
        public string? ToolTipText
        {
            get => (string?)GetValue(ToolTipTextProperty);
            set => SetValue(ToolTipTextProperty, value);
        }
        public static readonly DependencyProperty ToolTipTextProperty = DependencyProperty.Register(nameof(ToolTipText), typeof(string), typeof(TrayIcon),
            new PropertyMetadata(null, (d, _) => ((TrayIcon)d).ModifyIfAdded()));

        /// <summary>Khi <see cref="FrameworkElement.ContextMenu"/> chưa gán: dùng menu mặc định Open / Exit (mặc định <see langword="true"/>).</summary>
        public bool ShowDefaultMenu
        {
            get => (bool)GetValue(ShowDefaultMenuProperty);
            set => SetValue(ShowDefaultMenuProperty, value);
        }
        public static readonly DependencyProperty ShowDefaultMenuProperty = DependencyProperty.Register(nameof(ShowDefaultMenu), typeof(bool), typeof(TrayIcon),
            new PropertyMetadata(true));

        /// <summary>Chữ của mục "Open" trong menu mặc định.</summary>
        public string OpenMenuText
        {
            get => (string)GetValue(OpenMenuTextProperty);
            set => SetValue(OpenMenuTextProperty, value);
        }
        public static readonly DependencyProperty OpenMenuTextProperty = DependencyProperty.Register(nameof(OpenMenuText), typeof(string), typeof(TrayIcon),
            new PropertyMetadata("Open"));

        /// <summary>Chữ của mục "Exit" trong menu mặc định.</summary>
        public string ExitMenuText
        {
            get => (string)GetValue(ExitMenuTextProperty);
            set => SetValue(ExitMenuTextProperty, value);
        }
        public static readonly DependencyProperty ExitMenuTextProperty = DependencyProperty.Register(nameof(ExitMenuText), typeof(string), typeof(TrayIcon),
            new PropertyMetadata("Exit"));

        /// <summary>Nhấn đúp để mở/khôi phục cửa sổ (mặc định <see langword="true"/>).</summary>
        public bool OpenOnDoubleClick
        {
            get => (bool)GetValue(OpenOnDoubleClickProperty);
            set => SetValue(OpenOnDoubleClickProperty, value);
        }
        public static readonly DependencyProperty OpenOnDoubleClickProperty = DependencyProperty.Register(nameof(OpenOnDoubleClick), typeof(bool), typeof(TrayIcon),
            new PropertyMetadata(true));

        /// <summary>Nhấn một lần chuột trái để mở/khôi phục cửa sổ (mặc định <see langword="false"/>).</summary>
        public bool OpenOnLeftClick
        {
            get => (bool)GetValue(OpenOnLeftClickProperty);
            set => SetValue(OpenOnLeftClickProperty, value);
        }
        public static readonly DependencyProperty OpenOnLeftClickProperty = DependencyProperty.Register(nameof(OpenOnLeftClick), typeof(bool), typeof(TrayIcon),
            new PropertyMetadata(false));

        /// <summary>Lệnh chạy khi nhấn chuột trái (MVVM).</summary>
        public ICommand? LeftClickCommand
        {
            get => (ICommand?)GetValue(LeftClickCommandProperty);
            set => SetValue(LeftClickCommandProperty, value);
        }
        public static readonly DependencyProperty LeftClickCommandProperty = DependencyProperty.Register(nameof(LeftClickCommand), typeof(ICommand), typeof(TrayIcon));

        /// <summary>Lệnh chạy khi nhấn đúp (MVVM).</summary>
        public ICommand? DoubleClickCommand
        {
            get => (ICommand?)GetValue(DoubleClickCommandProperty);
            set => SetValue(DoubleClickCommandProperty, value);
        }
        public static readonly DependencyProperty DoubleClickCommandProperty = DependencyProperty.Register(nameof(DoubleClickCommand), typeof(ICommand), typeof(TrayIcon));

        /// <summary>Tham số cho <see cref="LeftClickCommand"/>/<see cref="DoubleClickCommand"/>.</summary>
        public object? CommandParameter
        {
            get => GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }
        public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(TrayIcon));

        private static readonly DependencyPropertyKey IsInTrayPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsInTray), typeof(bool), typeof(TrayIcon),
            new PropertyMetadata(false));
        public static readonly DependencyProperty IsInTrayProperty = IsInTrayPropertyKey.DependencyProperty;
        /// <summary>Biểu tượng đang có trong khay (chỉ đọc).</summary>
        public bool IsInTray => (bool)GetValue(IsInTrayProperty);

        /// <summary>
        /// Cửa sổ mà biểu tượng điều khiển (Open/Exit). ui:Window tự gán khi dùng thuộc tính Window.TrayIcon.
        /// <see langword="null"/> = <see cref="Application.MainWindow"/>.
        /// </summary>
        public System.Windows.Window? OwnerWindow { get; set; }

        /// <summary>Menu Open/Exit mặc định (tạo khi cần) — có thể thêm mục vào đây thay vì tự tạo menu mới.</summary>
        public ContextMenu DefaultMenu => _defaultMenu ??= CreateDefaultMenu();

        // ---------------------------------------------------------------------------------------------------
        // Khởi tạo
        // ---------------------------------------------------------------------------------------------------

        static TrayIcon()
        {
            // Visibility quyết định biểu tượng có trong khay hay không (Visible = hiện).
            VisibilityProperty.OverrideMetadata(typeof(TrayIcon), new FrameworkPropertyMetadata(Visibility.Visible, (d, _) => ((TrayIcon)d).QueueUpdate()));
            // ContextMenu tự định nghĩa được đưa vào cây logic để kế thừa DataContext/tài nguyên và để RoutedCommand đi lên TrayIcon → Window.
            ContextMenuProperty.OverrideMetadata(typeof(TrayIcon), new FrameworkPropertyMetadata(null, (d, e) => ((TrayIcon)d).OnMenuChanged(e.OldValue, e.NewValue)));
            CommandManager.RegisterClassCommandBinding(typeof(TrayIcon), new CommandBinding(OpenCommand, (s, _) => ((TrayIcon)s).RequestOpen()));
            CommandManager.RegisterClassCommandBinding(typeof(TrayIcon), new CommandBinding(ExitCommand, (s, _) => ((TrayIcon)s).RequestExit()));
        }

        public TrayIcon()
        {
            // Đăng ký trễ (sau khi XAML gán xong thuộc tính) để không thêm biểu tượng nhiều lần.
            QueueUpdate();
            // Dọn biểu tượng khi ứng dụng thoát (tránh biểu tượng "ma" còn lại trong khay).
            Dispatcher.ShutdownStarted += OnDispatcherShutdownStarted;
        }

        // ---------------------------------------------------------------------------------------------------
        // API công khai
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Hiện biểu tượng (Visibility = Visible).</summary>
        public void Show() => SetCurrentValue(VisibilityProperty, Visibility.Visible);

        /// <summary>Ẩn biểu tượng khỏi khay (Visibility = Collapsed).</summary>
        public void Hide() => SetCurrentValue(VisibilityProperty, Visibility.Collapsed);

        /// <summary>
        /// Hiện thông báo balloon (Windows 10/11 hiển thị dạng toast). Trả về <see langword="false"/> nếu biểu tượng chưa có trong khay.
        /// </summary>
        public bool ShowBalloon(string title, string message, TrayBalloonIcon icon = TrayBalloonIcon.Info, bool silent = false)
        {
            UpdateNow();
            if (!_isAdded) { return false; }

            var data = CreateData();
            data.uFlags = Shell32.NIF.INFO;
            data.szInfoTitle = Truncate(title, 63);
            data.szInfo = Truncate(string.IsNullOrEmpty(message) ? " " : message, 255);
            data.dwInfoFlags = icon switch
            {
                TrayBalloonIcon.Info => Shell32.NIIF.INFO,
                TrayBalloonIcon.Warning => Shell32.NIIF.WARNING,
                TrayBalloonIcon.Error => Shell32.NIIF.ERROR,
                TrayBalloonIcon.App => Shell32.NIIF.USER,
                _ => Shell32.NIIF.NONE
            };
            if (icon == TrayBalloonIcon.App) { data.hBalloonIcon = _hIcon; }
            if (silent) { data.dwInfoFlags |= Shell32.NIIF.NOSOUND; }
            return Shell32.Shell_NotifyIconW(Shell32.NIM.MODIFY, ref data);
        }

        /// <summary>Mở menu của biểu tượng tại vị trí chuột.</summary>
        public void OpenContextMenu()
        {
            ContextMenu? menu = ContextMenu ?? (ShowDefaultMenu ? DefaultMenu : null);
            if (menu is null) { return; }

            // Đưa cửa sổ ẩn lên foreground: nếu không, menu không tự đóng khi nhấn ra ngoài.
            if (_messageWindow is not null) { User32.SetForegroundWindow(_messageWindow.Handle); }
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        }

        /// <summary>Gỡ biểu tượng khỏi khay và giải phóng tài nguyên Win32 (HICON, cửa sổ ẩn).</summary>
        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            Dispatcher.ShutdownStarted -= OnDispatcherShutdownStarted;

            RemoveIcon();
            DestroyIconHandle();
            if (_messageWindow is not null)
            {
                _messageWindow.RemoveHook(WndProc);
                _messageWindow.Dispose();
                _messageWindow = null;
            }
            if (_defaultMenu is not null) { _defaultMenu.IsOpen = false; }
            if (ContextMenu is not null) { ContextMenu.IsOpen = false; }
            GC.SuppressFinalize(this);
        }

        // ---------------------------------------------------------------------------------------------------
        // Hành vi mặc định (Open / Exit)
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Phát <see cref="OpenRequested"/>; nếu không ai xử lý thì khôi phục cửa sổ chủ.</summary>
        public void RequestOpen()
        {
            var args = new RoutedEventArgs(OpenRequestedEvent, this);
            RaiseEvent(args);
            if (args.Handled) { return; }

            System.Windows.Window? window = OwnerWindow ?? Application.Current?.MainWindow;
            if (window is Window uiWindow) { uiWindow.RestoreFromTray(); }
            else if (window is not null) { RestoreWindow(window); }
        }

        /// <summary>Phát <see cref="ExitRequested"/>; nếu không ai xử lý thì thoát thật ứng dụng.</summary>
        public void RequestExit()
        {
            var args = new RoutedEventArgs(ExitRequestedEvent, this);
            RaiseEvent(args);
            if (args.Handled) { return; }

            System.Windows.Window? window = OwnerWindow ?? Application.Current?.MainWindow;
            if (window is Window uiWindow) { uiWindow.ExitApplication(); return; }
            if (Application.Current is { } app) { app.Shutdown(); }
            else { window?.Close(); }
        }

        /// <summary>Khôi phục một cửa sổ WPF bất kỳ (hiện, bỏ thu nhỏ, kích hoạt).</summary>
        internal static void RestoreWindow(System.Windows.Window window)
        {
            window.Show();
            if (window.WindowState == WindowState.Minimized) { window.WindowState = WindowState.Normal; }
            window.Activate();
            // Đảo Topmost để chắc chắn cửa sổ nổi lên trên (Windows chặn SetForegroundWindow trong một số trường hợp).
            bool top = window.Topmost;
            window.Topmost = true;
            window.Topmost = top;
            window.Focus();
        }

        private ContextMenu CreateDefaultMenu()
        {
            var open = new MenuItem { FontWeight = FontWeights.SemiBold, Icon = new Contellation.Icons.Icon { Kind = "fa:WindowRestore" } };
            open.SetBinding(HeaderedItemsControl.HeaderProperty, new Binding(nameof(OpenMenuText)) { Source = this });
            open.Click += (_, _) => RequestOpen();

            var exit = new MenuItem { Icon = new Contellation.Icons.Icon { Kind = "fa:RightFromBracket" } };
            exit.SetBinding(HeaderedItemsControl.HeaderProperty, new Binding(nameof(ExitMenuText)) { Source = this });
            exit.Click += (_, _) => RequestExit();

            var menu = new ContextMenu();
            menu.Items.Add(open);
            menu.Items.Add(new Separator());
            menu.Items.Add(exit);
            AddLogicalChild(menu);
            return menu;
        }

        // ---------------------------------------------------------------------------------------------------
        // Cây logic (ContextMenu tự định nghĩa + menu mặc định)
        // ---------------------------------------------------------------------------------------------------

        private void OnMenuChanged(object? oldValue, object? newValue)
        {
            if (_logicalMenu is not null && ReferenceEquals(_logicalMenu, oldValue))
            {
                RemoveLogicalChild(_logicalMenu);
                _logicalMenu = null;
            }
            if (newValue is ContextMenu menu && menu.Parent is null)
            {
                AddLogicalChild(menu);
                _logicalMenu = menu;
            }
        }

        /// <inheritdoc />
        protected override IEnumerator LogicalChildren
        {
            get
            {
                var list = new List<object>();
                if (_logicalMenu is not null) { list.Add(_logicalMenu); }
                if (_defaultMenu is not null) { list.Add(_defaultMenu); }
                return list.GetEnumerator();
            }
        }

        // ---------------------------------------------------------------------------------------------------
        // Win32
        // ---------------------------------------------------------------------------------------------------

        private void QueueUpdate()
        {
            if (_updateQueued || _disposed) { return; }
            _updateQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                _updateQueued = false;
                UpdateNow();
            }));
        }

        /// <summary>Đồng bộ trạng thái thật trong khay với <see cref="UIElement.Visibility"/>.</summary>
        private void UpdateNow()
        {
            if (_disposed) { return; }
            bool shouldShow = Visibility == Visibility.Visible;
            if (shouldShow && !_isAdded) { AddIcon(); }
            else if (!shouldShow && _isAdded) { RemoveIcon(); }
        }

        private void EnsureMessageWindow()
        {
            if (_messageWindow is not null) { return; }
            // Cửa sổ ẩn cấp cao nhất (không dùng HWND_MESSAGE vì cửa sổ message-only không nhận được broadcast "TaskbarCreated").
            var parameters = new HwndSourceParameters($"ContellationTrayIcon_{_id}")
            {
                Width = 0,
                Height = 0,
                WindowStyle = unchecked((int)0x80000000),   // WS_POPUP, không có WS_VISIBLE
                ExtendedWindowStyle = 0x00000080,           // WS_EX_TOOLWINDOW: không hiện trên taskbar/Alt+Tab
                ParentWindow = IntPtr.Zero
            };
            _messageWindow = new HwndSource(parameters);
            _messageWindow.AddHook(WndProc);
        }

        private Shell32.NOTIFYICONDATAW CreateData()
        {
            return new Shell32.NOTIFYICONDATAW
            {
                cbSize = Marshal.SizeOf<Shell32.NOTIFYICONDATAW>(),
                hWnd = _messageWindow?.Handle ?? IntPtr.Zero,
                uID = _id,
                szTip = string.Empty,
                szInfo = string.Empty,
                szInfoTitle = string.Empty
            };
        }

        private Shell32.NOTIFYICONDATAW CreateFullData()
        {
            if (_hIcon == IntPtr.Zero) { _hIcon = CreateIconHandle(); }
            var data = CreateData();
            data.uFlags = Shell32.NIF.MESSAGE | Shell32.NIF.ICON | Shell32.NIF.TIP;
            data.uCallbackMessage = CallbackMessage;
            data.hIcon = _hIcon;
            data.szTip = Truncate(GetEffectiveToolTip(), 127);
            return data;
        }

        private void AddIcon()
        {
            EnsureMessageWindow();
            var data = CreateFullData();
            _isAdded = Shell32.Shell_NotifyIconW(Shell32.NIM.ADD, ref data);
            SetValue(IsInTrayPropertyKey, _isAdded);
        }

        private void ModifyIfAdded()
        {
            if (!_isAdded) { return; }
            var data = CreateFullData();
            Shell32.Shell_NotifyIconW(Shell32.NIM.MODIFY, ref data);
        }

        private void RemoveIcon()
        {
            if (!_isAdded) { return; }
            var data = CreateData();
            Shell32.Shell_NotifyIconW(Shell32.NIM.DELETE, ref data);
            _isAdded = false;
            SetValue(IsInTrayPropertyKey, false);
        }

        private void OnIconChanged()
        {
            // Giải phóng HICON cũ và tạo lại theo Icon mới.
            DestroyIconHandle();
            ModifyIfAdded();
        }

        private string GetEffectiveToolTip()
        {
            if (!string.IsNullOrEmpty(ToolTipText)) { return ToolTipText!; }
            System.Windows.Window? window = OwnerWindow ?? Application.Current?.MainWindow;
            if (!string.IsNullOrEmpty(window?.Title)) { return window!.Title; }
            return AppDomain.CurrentDomain.FriendlyName;
        }

        private IntPtr CreateIconHandle()
        {
            ImageSource? source = Icon ?? (OwnerWindow ?? Application.Current?.MainWindow)?.Icon;
            if (source is not null)
            {
                IntPtr fromImage = CreateHIconFromImage(source);
                if (fromImage != IntPtr.Zero) { return fromImage; }
            }

            // Không có ảnh → lấy biểu tượng nhỏ của file exe.
            try
            {
                string? exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe))
                {
                    var small = new IntPtr[1];
                    if (Shell32.ExtractIconExW(exe!, 0, null, small, 1) > 0 && small[0] != IntPtr.Zero) { return small[0]; }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TrayIcon: không lấy được biểu tượng exe - {ex.Message}");
            }
            return IntPtr.Zero;
        }

        /// <summary>Vẽ ImageSource (bitmap hoặc vector) ra PNG rồi tạo HICON bằng CreateIconFromResourceEx.</summary>
        private static IntPtr CreateHIconFromImage(ImageSource source)
        {
            try
            {
                int size = User32.GetSystemMetrics(User32.SM.CXSMICON);
                if (size <= 0) { size = 16; }

                var visual = new DrawingVisual();
                using (DrawingContext dc = visual.RenderOpen())
                {
                    dc.DrawImage(source, new Rect(0, 0, size, size));
                }
                var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(visual);

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = new MemoryStream();
                encoder.Save(stream);
                byte[] bytes = stream.ToArray();
                return User32.CreateIconFromResourceEx(bytes, (uint)bytes.Length, true, 0x00030000, size, size, 0);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TrayIcon: không tạo được HICON từ ImageSource - {ex.Message}");
                return IntPtr.Zero;
            }
        }

        private void DestroyIconHandle()
        {
            if (_hIcon == IntPtr.Zero) { return; }
            User32.DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == CallbackMessage)
            {
                // Chế độ cũ (không NIM_SETVERSION): lParam = thông điệp chuột / NIN_*.
                int evt = (int)((long)lParam & 0xFFFF);
                switch (evt)
                {
                    case WM_LBUTTONUP:
                        RaiseEvent(new RoutedEventArgs(TrayLeftClickEvent, this));
                        ExecuteCommand(LeftClickCommand);
                        if (OpenOnLeftClick) { RequestOpen(); }
                        break;
                    case WM_LBUTTONDBLCLK:
                        RaiseEvent(new RoutedEventArgs(TrayDoubleClickEvent, this));
                        ExecuteCommand(DoubleClickCommand);
                        if (OpenOnDoubleClick) { RequestOpen(); }
                        break;
                    case WM_RBUTTONUP:
                        var right = new RoutedEventArgs(TrayRightClickEvent, this);
                        RaiseEvent(right);
                        if (!right.Handled) { OpenContextMenu(); }
                        break;
                    case WM_MBUTTONUP:
                        RaiseEvent(new RoutedEventArgs(TrayMiddleClickEvent, this));
                        break;
                    case Shell32.NIN_BALLOONUSERCLICK:
                        RaiseEvent(new RoutedEventArgs(BalloonClickedEvent, this));
                        break;
                    case Shell32.NIN_BALLOONTIMEOUT:
                    case Shell32.NIN_BALLOONHIDE:
                        RaiseEvent(new RoutedEventArgs(BalloonClosedEvent, this));
                        break;
                }
                handled = true;
            }
            else if (_taskbarCreatedMessage != 0 && msg == (int)_taskbarCreatedMessage)
            {
                // Explorer khởi động lại: thêm lại biểu tượng nếu đang hiện.
                _isAdded = false;
                UpdateNow();
            }
            return IntPtr.Zero;
        }

        private void ExecuteCommand(ICommand? command)
        {
            if (command is not null && command.CanExecute(CommandParameter)) { command.Execute(CommandParameter); }
        }

        private void OnDispatcherShutdownStarted(object? sender, EventArgs e) => Dispose();

        private static string Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? string.Empty : (value!.Length <= max ? value : value.Substring(0, max));
    }
}
