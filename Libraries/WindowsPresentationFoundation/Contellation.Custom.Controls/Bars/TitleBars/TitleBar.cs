using Contellation.Custom.Enums;
using Contellation.Custom.Events;
using Contellation.Custom.Extensions;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Helpers;
using Contellation.Custom.Interops;
using Contellation.Custom.Structs;
using System.Diagnostics;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using static Contellation.Custom.Interops.User32;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Thanh tiêu đề cửa sổ: biểu tượng, tiêu đề, nội dung phụ và các nút Thu nhỏ / Phóng to / Khôi phục / Đóng / Trợ giúp.
    /// </summary>
    /// <remarks>
    /// Template mặc định nằm ở <c>Bars/TitleBars/TitleBar.xaml</c> và được dùng trong template của <c>ui:Window</c>.
    /// Các phần template đều tuỳ chọn: thiếu phần nào thì chức năng tương ứng bị bỏ qua, không ném ngoại lệ.
    /// Nút Phóng to tự đổi sang Khôi phục bằng trigger <see cref="Button.TypeAction"/>, không có PART_RestoreButton riêng.
    /// Hướng dẫn dùng: <c>Bars/TitleBars/ReadMe.md</c>.
    /// </remarks>
    [TemplatePart(Name = ElementMainGrid, Type = typeof(System.Windows.Controls.Grid))]
    [TemplatePart(Name = ElementIcon, Type = typeof(System.Windows.Controls.ContentPresenter))]
    [TemplatePart(Name = ElementHelpButton, Type = typeof(Button))]
    [TemplatePart(Name = ElementMinimizeButton, Type = typeof(Button))]
    [TemplatePart(Name = ElementMaximizeButton, Type = typeof(Button))]
    [TemplatePart(Name = ElementCloseButton, Type = typeof(Button))]
    public partial class TitleBar : System.Windows.Controls.Control
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="TitleBar"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static TitleBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TitleBar), new FrameworkPropertyMetadata(typeof(TitleBar)));
        }

        private const string ElementIcon = "PART_Icon";
        private const string ElementMainGrid = "PART_MainGrid";
        private const string ElementHelpButton = "PART_HelpButton";
        private const string ElementMinimizeButton = "PART_MinimizeButton";
        private const string ElementMaximizeButton = "PART_MaximizeButton";
        private const string ElementCloseButton = "PART_CloseButton";

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): dpiScale → _dpiScale. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static DpiScale? _dpiScale;

        private DependencyObject? _parentWindow;
        private HwndSource? _hwndSource;

        /// <summary>Phát sau mỗi thông điệp cửa sổ được hook HWND xử lý, cho phép ứng dụng can thiệp thêm.</summary>
        public event EventHandler<HwndProcEventArgs>? WndProcInvoked;

        /// <summary>Tiêu đề hiện bên cạnh biểu tượng, ở phía trái thanh.</summary>
        /// <remarks>Mặc định <see langword="null"/>. Template của <c>ui:Window</c> gắn với <c>Window.Title</c>.</remarks>
        public string? Title
        {
            get => (string?)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Title"/>.</summary>
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>Nội dung bổ sung bên phải vùng tiêu đề (trước nhóm nút điều hướng).</summary>
        /// <remarks>
        /// Mặc định <see langword="null"/>. Hàm tạo gán một <see cref="System.Windows.Controls.TextBlock"/> ràng buộc với <see cref="Title"/>;
        /// gán lại trong XAML sẽ thay thế nội dung đó.
        /// </remarks>
        public object? Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Header"/>.</summary>
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>Nội dung vùng giữa thanh tiêu đề, dành cho template tùy chỉnh.</summary>
        /// <remarks>Mặc định <see langword="null"/>. Template mặc định hiện chưa trình bày thuộc tính này.</remarks>
        public object? CenterContent
        {
            get => GetValue(CenterContentProperty);
            set => SetValue(CenterContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CenterContent"/>.</summary>
        public static readonly DependencyProperty CenterContentProperty = DependencyProperty.Register(
            nameof(CenterContent),
            typeof(object),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>Nội dung phía cuối thanh tiêu đề, dành cho template tùy chỉnh.</summary>
        /// <remarks>Mặc định <see langword="null"/>. Template mặc định hiện chưa trình bày thuộc tính này.</remarks>
        public object? TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="TrailingContent"/>.</summary>
        public static readonly DependencyProperty TrailingContentProperty = DependencyProperty.Register(
            nameof(TrailingContent),
            typeof(object),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>Cho biết cửa sổ đang phóng to. Chỉ được gán từ bên trong thư viện.</summary>
        /// <remarks>Mặc định <see langword="false"/>. Đồng bộ với <see cref="Window.WindowState"/> của cửa sổ cha.</remarks>
        public bool IsMaximized
        {
            get => (bool)GetValue(IsMaximizedProperty);
            internal set => SetValue(IsMaximizedProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsMaximized"/>.</summary>
        public static readonly DependencyProperty IsMaximizedProperty = DependencyProperty.Register(
            nameof(IsMaximized),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(false)
        );

        /// <summary>
        /// Khi <see langword="true"/>, nút Đóng gọi <see cref="Application.Shutdown"/> thay vì chỉ đóng cửa sổ hiện tại.
        /// </summary>
        /// <remarks>Mặc định <see langword="false"/>.</remarks>
        public bool ForceShutdown
        {
            get => (bool)GetValue(ForceShutdownProperty);
            set => SetValue(ForceShutdownProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ForceShutdown"/>.</summary>
        public static readonly DependencyProperty ForceShutdownProperty = DependencyProperty.Register(
            nameof(ForceShutdown),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(false)
        );

        /// <summary>Hiện nút Phóng to / Khôi phục.</summary>
        /// <remarks>Mặc định <see langword="true"/>.</remarks>
        public bool ShowMaximize
        {
            get => (bool)GetValue(ShowMaximizeProperty);
            set => SetValue(ShowMaximizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowMaximize"/>.</summary>
        public static readonly DependencyProperty ShowMaximizeProperty = DependencyProperty.Register(
            nameof(ShowMaximize),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(true)
        );

        /// <summary>Hiện nút Thu nhỏ.</summary>
        /// <remarks>Mặc định <see langword="true"/>.</remarks>
        public bool ShowMinimize
        {
            get => (bool)GetValue(ShowMinimizeProperty);
            set => SetValue(ShowMinimizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowMinimize"/>.</summary>
        public static readonly DependencyProperty ShowMinimizeProperty = DependencyProperty.Register(
            nameof(ShowMinimize),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(true)
        );

        /// <summary>Hiện nút Trợ giúp (mặc định ẩn). Nhấn nút chỉ phát sự kiện <see cref="HelpClicked"/>, không có hành vi sẵn.</summary>
        /// <remarks>Mặc định <see langword="false"/>.</remarks>
        public bool ShowHelp
        {
            get => (bool)GetValue(ShowHelpProperty);
            set => SetValue(ShowHelpProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowHelp"/>.</summary>
        public static readonly DependencyProperty ShowHelpProperty = DependencyProperty.Register(
            nameof(ShowHelp),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(false)
        );

        /// <summary>Hiện nút Đóng.</summary>
        /// <remarks>Mặc định <see langword="true"/>.</remarks>
        public bool ShowClose
        {
            get => (bool)GetValue(ShowCloseProperty);
            set => SetValue(ShowCloseProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowClose"/>.</summary>
        public static readonly DependencyProperty ShowCloseProperty = DependencyProperty.Register(
            nameof(ShowClose),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(true)
        );

        /// <summary>Cho phép phóng to / khôi phục. Khi <see langword="false"/>, nhấn nút Phóng to sẽ không đổi trạng thái cửa sổ.</summary>
        /// <remarks>Mặc định <see langword="true"/>.</remarks>
        public bool CanMaximize
        {
            get => (bool)GetValue(CanMaximizeProperty);
            set => SetValue(CanMaximizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CanMaximize"/>.</summary>
        public static readonly DependencyProperty CanMaximizeProperty = DependencyProperty.Register(
            nameof(CanMaximize),
            typeof(bool),
            typeof(TitleBar),
            new PropertyMetadata(true)
        );

        /// <summary>
        /// Biểu tượng góc trái thanh tiêu đề. Nhận chuỗi Kind (<c>fa:House</c>), enum, <c>IconGlyph</c>,
        /// <see cref="ImageSource"/>, <see cref="UIElement"/>, hoặc đường dẫn/URI ảnh.
        /// </summary>
        /// <remarks>
        /// Mặc định <see langword="null"/> (ẩn phần biểu tượng). Template dùng <c>IconContentConverter</c> để vẽ.
        /// Template của <c>ui:Window</c> gắn với <c>Window.Icon</c> (ảnh). Có thể ghi đè bằng Kind: <c>Icon="fa:House"</c>.
        /// </remarks>
        public object? Icon
        {
            get => GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Icon"/>.</summary>
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            nameof(Icon),
            typeof(object),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>Khi <see langword="true"/>, nhấn đúp lên biểu tượng sẽ đóng cửa sổ (qua hit-test HWND).</summary>
        /// <remarks>Mặc định <see langword="false"/>.</remarks>
        public bool CloseWindowByDoubleClickOnIcon
        {
            get => (bool)GetValue(CloseWindowByDoubleClickOnIconProperty);
            set => SetValue(CloseWindowByDoubleClickOnIconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CloseWindowByDoubleClickOnIcon"/>.</summary>
        public static readonly DependencyProperty CloseWindowByDoubleClickOnIconProperty =
            DependencyProperty.Register(
                nameof(CloseWindowByDoubleClickOnIcon),
                typeof(bool),
                typeof(TitleBar),
                new PropertyMetadata(false)
            );

        /// <summary>Phát khi nhấn nút Đóng, ngay trước khi đóng cửa sổ hoặc tắt ứng dụng.</summary>
        public event TypedEventHandler<TitleBar, RoutedEventArgs> CloseClicked
        {
            add => AddHandler(CloseClickedEvent, value);
            remove => RemoveHandler(CloseClickedEvent, value);
        }

        /// <summary>Định danh sự kiện định tuyến <see cref="CloseClicked"/>.</summary>
        public static readonly RoutedEvent CloseClickedEvent = EventManager.RegisterRoutedEvent(
            nameof(CloseClicked),
            RoutingStrategy.Bubble,
            typeof(TypedEventHandler<Button, RoutedEventArgs>),
            typeof(TitleBar)
        );

        /// <summary>Phát khi nhấn nút Phóng to hoặc Khôi phục, ngay trước khi đổi trạng thái cửa sổ.</summary>
        public event TypedEventHandler<TitleBar, RoutedEventArgs> MaximizeClicked
        {
            add => AddHandler(MaximizeClickedEvent, value);
            remove => RemoveHandler(MaximizeClickedEvent, value);
        }

        /// <summary>Định danh sự kiện định tuyến <see cref="MaximizeClicked"/>.</summary>
        public static readonly RoutedEvent MaximizeClickedEvent = EventManager.RegisterRoutedEvent(
            nameof(MaximizeClicked),
            RoutingStrategy.Bubble,
            typeof(TypedEventHandler<Button, RoutedEventArgs>),
            typeof(TitleBar)
        );

        /// <summary>Phát khi nhấn nút Thu nhỏ, ngay trước khi thu nhỏ cửa sổ.</summary>
        public event TypedEventHandler<TitleBar, RoutedEventArgs> MinimizeClicked
        {
            add => AddHandler(MinimizeClickedEvent, value);
            remove => RemoveHandler(MinimizeClickedEvent, value);
        }

        /// <summary>Định danh sự kiện định tuyến <see cref="MinimizeClicked"/>.</summary>
        public static readonly RoutedEvent MinimizeClickedEvent = EventManager.RegisterRoutedEvent(
            nameof(MinimizeClicked),
            RoutingStrategy.Bubble,
            typeof(TypedEventHandler<Button, RoutedEventArgs>),
            typeof(TitleBar)
        );

        /// <summary>Phát khi nhấn nút Trợ giúp. Ứng dụng tự xử lý (thanh tiêu đề không mở cửa sổ trợ giúp sẵn).</summary>
        public event TypedEventHandler<TitleBar, RoutedEventArgs> HelpClicked
        {
            add => AddHandler(HelpClickedEvent, value);
            remove => RemoveHandler(HelpClickedEvent, value);
        }

        /// <summary>Định danh sự kiện định tuyến <see cref="HelpClicked"/>.</summary>
        public static readonly RoutedEvent HelpClickedEvent = EventManager.RegisterRoutedEvent(
            nameof(HelpClicked),
            RoutingStrategy.Bubble,
            typeof(TypedEventHandler<Button, RoutedEventArgs>),
            typeof(TitleBar)
        );

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="TemplateButtonCommand"/>.</summary>
        public static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(
            nameof(TemplateButtonCommand),
            typeof(IRelayCommand),
            typeof(TitleBar),
            new PropertyMetadata(null)
        );

        /// <summary>
        /// Lệnh các nút trong template gọi, tham số là <see cref="ButtonAction"/>.
        /// Được gán trong hàm tạo; không cần gán từ XAML.
        /// </summary>
        public IRelayCommand TemplateButtonCommand => (IRelayCommand)GetValue(TemplateButtonCommandProperty);

        /// <summary>
        /// Thay hành vi phóng to / khôi phục mặc định. Nếu khác <see langword="null"/>, được gọi thay cho đổi <see cref="Window.WindowState"/>.
        /// </summary>
        public Action<TitleBar, System.Windows.Window>? MaximizeActionOverride { get; set; }

        /// <summary>
        /// Thay hành vi thu nhỏ mặc định. Nếu khác <see langword="null"/>, được gọi thay cho đổi <see cref="Window.WindowState"/>.
        /// </summary>
        public Action<TitleBar, System.Windows.Window>? MinimizeActionOverride { get; set; }

        //private readonly Button[] _buttons = new Button[4];
        private readonly List<Button> _buttons = new List<Button>();
        private readonly TextBlock _titleBlock;
        private System.Windows.Window _currentWindow = null!;

        /*private System.Windows.Controls.Grid _mainGrid = null!;*/
        private System.Windows.Controls.ContentPresenter? _icon;

        /// <summary>
        /// Khởi tạo thanh tiêu đề: gán <see cref="TemplateButtonCommand"/>, tạo chữ tiêu đề mặc định cho <see cref="Header"/>,
        /// và đăng ký nạp/gỡ để gắn hook cửa sổ.
        /// </summary>
        public TitleBar()
        {
            SetValue(TemplateButtonCommandProperty, new RelayCommand<ButtonAction>(OnTemplateButtonClick));

            _dpiScale ??= VisualTreeHelper.GetDpi(this);

            _titleBlock = new TextBlock();
            _titleBlock.VerticalAlignment = VerticalAlignment.Center;
            _ = _titleBlock.SetBinding(
                System.Windows.Controls.TextBlock.TextProperty,
                new Binding(nameof(Title)) { Source = this }
            );
            _ = _titleBlock.SetBinding(
                System.Windows.Controls.TextBlock.FontSizeProperty,
                new Binding(nameof(FontSize)) { Source = this }
            );
            _ = _titleBlock.SetBinding(
                System.Windows.Controls.TextBlock.FontWeightProperty,
                new Binding(nameof(FontWeight)) { Source = this }
            );
            Header = _titleBlock;


            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <inheritdoc />
        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
        }

        /// <summary>Gắn thanh tiêu đề vào cửa sổ cha và hook HWND (bỏ qua khi đang ở chế độ thiết kế).</summary>
        /// <param name="sender">Nguồn sự kiện.</param>
        /// <param name="e">Dữ liệu sự kiện.</param>
        protected virtual void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (DesignerHelper.IsInDesignMode) { return; }

            System.Windows.Window? window = System.Windows.Window.GetWindow(this);
            if (window is null) { return; }

            // Gỡ đăng ký cũ trước (Loaded có thể chạy nhiều lần, ví dụ khi control được nạp lại).
            DetachFromWindow();
            _currentWindow = window;

            if (_currentWindow.WindowState == WindowState.Maximized)
            {
                SetCurrentValue(IsMaximizedProperty, true);
                _currentWindow.SetCurrentValue(Window.WindowStateProperty, WindowState.Maximized);
            }

            _currentWindow.StateChanged += OnParentWindowStateChanged;

            IntPtr handle = new WindowInteropHelper(_currentWindow).Handle;
            if (handle != IntPtr.Zero && _currentWindow.IsLoaded)
            {
                // Cửa sổ đã hiển thị (TitleBar được nạp lại): gắn hook ngay.
                AttachHwndHook(handle);
            }
            else
            {
                // Lần đầu: chờ nội dung render xong để hỗ trợ SizeToContent.
                _currentWindow.ContentRendered += OnWindowContentRendered;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            // Không gỡ Loaded/Unloaded của chính control để lần nạp lại vẫn hoạt động;
            // chỉ gỡ các handler gắn vào cửa sổ để tránh giữ tham chiếu (rò rỉ bộ nhớ).
            DetachFromWindow();
        }

        private void DetachFromWindow()
        {
            if (_currentWindow is not null)
            {
                _currentWindow.StateChanged -= OnParentWindowStateChanged;
                _currentWindow.ContentRendered -= OnWindowContentRendered;
            }

            _hwndSource?.RemoveHook(HwndSourceHook);
            _hwndSource = null;
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private void AttachHwndHook(IntPtr handle)
        {
            _hwndSource?.RemoveHook(HwndSourceHook);
            _hwndSource = HwndSource.FromHwnd(handle);
            _hwndSource?.AddHook(HwndSourceHook);
        }

        /// <summary>
        /// Tìm các phần template (biểu tượng, nút điều hướng) và gắn lại sự kiện chuột phải cho menu hệ thống.
        /// Thiếu phần nào thì bỏ qua, không ném ngoại lệ.
        /// </summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _parentWindow = VisualTreeHelper.GetParent(this);

            while (_parentWindow is not null and not Window)
            {
                _parentWindow = VisualTreeHelper.GetParent(_parentWindow);
            }

            // OnApplyTemplate có thể chạy nhiều lần (đổi template/style): gỡ trước khi gắn lại.
            MouseRightButtonUp -= TitleBar_MouseRightButtonUp;
            MouseRightButtonUp += TitleBar_MouseRightButtonUp;

            _icon = GetTemplatePart<System.Windows.Controls.ContentPresenter>(ElementIcon);

            _buttons.Clear();
            AddButtonPart(ElementMaximizeButton);
            AddButtonPart(ElementMinimizeButton);
            AddButtonPart(ElementCloseButton);
            AddButtonPart(ElementHelpButton);
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private void AddButtonPart(string partName)
        {
            if (GetTemplatePart<Button>(partName) is Button button)
            {
                _buttons.Add(button);
            }
        }


        private void CloseWindow()
        {
            Debug.WriteLine(
                $"INFO | {typeof(TitleBar)}.CloseWindow:ForceShutdown -  {ForceShutdown}",
                "Contellation.Custom.Controls.TitleBar"
            );

            if (ForceShutdown)
            {
                Application.Current.Shutdown();
                return;
            }

            _currentWindow.Close();
        }

        private void MinimizeWindow()
        {
            if (MinimizeActionOverride is not null)
            {
                MinimizeActionOverride(this, _currentWindow);

                return;
            }

            _currentWindow.SetCurrentValue(Window.WindowStateProperty, WindowState.Minimized);
        }

        private void MaximizeWindow()
        {
            if (!CanMaximize) { return; }

            if (MaximizeActionOverride is not null)
            {
                MaximizeActionOverride(this, _currentWindow);

                return;
            }

            if (_currentWindow.WindowState == WindowState.Normal)
            {
                SetCurrentValue(IsMaximizedProperty, true);
                _currentWindow.SetCurrentValue(Window.WindowStateProperty, WindowState.Maximized);
            }
            else
            {
                SetCurrentValue(IsMaximizedProperty, false);
                _currentWindow.SetCurrentValue(Window.WindowStateProperty, WindowState.Normal);
            }
        }

        private void OnParentWindowStateChanged(object? sender, EventArgs e)
        {
            if (IsMaximized != (_currentWindow.WindowState == WindowState.Maximized))
            {
                SetCurrentValue(IsMaximizedProperty, _currentWindow.WindowState == WindowState.Maximized);
            }
        }

        private void OnTemplateButtonClick(ButtonAction buttonType)
        {
            switch (buttonType)
            {
                case ButtonAction.Maximize
                or ButtonAction.Restore:
                    RaiseEvent(new RoutedEventArgs(MaximizeClickedEvent, this));
                    MaximizeWindow();
                    break;

                case ButtonAction.Close:
                    RaiseEvent(new RoutedEventArgs(CloseClickedEvent, this));
                    CloseWindow();
                    break;

                case ButtonAction.Minimize:
                    RaiseEvent(new RoutedEventArgs(MinimizeClickedEvent, this));
                    MinimizeWindow();
                    break;

                case ButtonAction.Help:
                    RaiseEvent(new RoutedEventArgs(HelpClickedEvent, this));
                    break;
            }
        }

        private void OnWindowContentRendered(object? sender, EventArgs e)
        {
            if (sender is not Window window) { return; }

            window.ContentRendered -= OnWindowContentRendered;

            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero)
            {
                AttachHwndHook(handle);
            }
        }

        private IntPtr HwndSourceHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            var message = (User32.WM)msg;

            if (message is not (User32.WM.NCHITTEST or User32.WM.NCMOUSELEAVE or User32.WM.NCLBUTTONDOWN or User32.WM.NCLBUTTONUP))
            {
                return IntPtr.Zero;
            }

            foreach (Button button in _buttons)
            {
                if (button is null || !button.ReactToHwndHook(message, lParam, out IntPtr returnIntPtr))
                {
                    continue;
                }

                // Fix for when sometimes, button hover backgrounds aren't cleared correctly, causing multiple buttons to appear as if hovered.
                foreach (Button anotherButton in _buttons)
                {
                    if (anotherButton is null || anotherButton == button) { continue; }

                    if (anotherButton.IsHovered && button.IsHovered)
                    {
                        anotherButton.RemoveHover();
                    }
                }

                handled = true;
                return returnIntPtr;
            }

            bool isMouseOverHeaderContent = false;
            IntPtr htResult = (IntPtr)WM_NCHITTEST.HTNOWHERE;

            if (message == User32.WM.NCHITTEST && Header is UIElement headerUiElement)
            {
                isMouseOverHeaderContent = headerUiElement.IsMouseOverElement(lParam);
            }

            var e = new HwndProcEventArgs(hwnd, msg, wParam, lParam, isMouseOverHeaderContent);
            WndProcInvoked?.Invoke(this, e);

            if (e.ReturnValue != null)
            {
                handled = e.Handled;
                return e.ReturnValue ?? IntPtr.Zero;
            }

            switch (message)
            {
                case User32.WM.NCHITTEST when CloseWindowByDoubleClickOnIcon && _icon is not null && _icon.IsMouseOverElement(lParam):
                    // Ideally, clicking on the icon should open the system menu, but when the system menu is opened manually, double-clicking on the icon does not close the window
                    handled = true;
                    return (IntPtr)User32.WM_NCHITTEST.HTSYSMENU;
                case User32.WM.NCHITTEST when htResult != (IntPtr)WM_NCHITTEST.HTNOWHERE:
                    handled = true;
                    return htResult;
                case User32.WM.NCHITTEST when this.IsMouseOverElement(lParam) && !isMouseOverHeaderContent:
                    handled = true;
                    return (IntPtr)User32.WM_NCHITTEST.HTCAPTION;
                default:
                    return IntPtr.Zero;
            }
        }

        private void TitleBar_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            Point point = PointToScreen(e.GetPosition(this));

            if (_parentWindow is not System.Windows.Window window) { return; }

            _dpiScale ??= VisualTreeHelper.GetDpi(this);

            SystemCommands.ShowSystemMenu(
                window,
                new Point(point.X / _dpiScale.Value.DpiScaleX, point.Y / _dpiScale.Value.DpiScaleY)
            );
        }

        private void WmGetMinMaxInfo(IntPtr hwnd, IntPtr lParam)
        {
            var mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));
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

            Marshal.StructureToPtr(mmi, lParam, true);
        }

        /// <summary>
        /// Lấy phần template theo tên; trả về <see langword="null"/> nếu template không có phần đó hoặc sai kiểu.
        /// </summary>
        /// <typeparam name="T">Kiểu phần cần lấy.</typeparam>
        /// <param name="name">Tên phần (ví dụ <c>PART_CloseButton</c>).</param>
        /// <returns>Phần đã tìm thấy, hoặc <see langword="null"/>.</returns>
        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private T? GetTemplatePart<T>(string name) where T : DependencyObject
        {
            return GetTemplateChild(name) as T;
        }
    }
}
