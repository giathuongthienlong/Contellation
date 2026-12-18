using Contellation.Custom.Enums.Control;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Thêm mới (TitleBar/Window): hành vi nút Đóng (đóng hẳn / thu nhỏ / ẩn xuống khay), thu nhỏ xuống khay,
    /// và tích hợp <see cref="Controls.TrayIcon"/>. Tách thành file partial để không trộn với phần giao diện của Window.cs.
    /// </summary>
    public partial class Window
    {
        private Controls.TrayIcon? _defaultTrayIcon;
        private Controls.TrayIcon? _logicalTrayIcon;
        private bool _forceClose;
        private WindowState _restoreState = WindowState.Normal;

        /// <summary>
        /// Hành vi khi bấm Đóng (nút X của TitleBar, Alt+F4, <see cref="System.Windows.Window.Close"/>):
        /// <see cref="WindowCloseBehavior.Close"/> (mặc định), <see cref="WindowCloseBehavior.Minimize"/>, <see cref="WindowCloseBehavior.HideToTray"/>.
        /// </summary>
        public WindowCloseBehavior CloseBehavior
        {
            get => (WindowCloseBehavior)GetValue(CloseBehaviorProperty);
            set => SetValue(CloseBehaviorProperty, value);
        }
        public static readonly DependencyProperty CloseBehaviorProperty = DependencyProperty.Register(nameof(CloseBehavior), typeof(WindowCloseBehavior),
            typeof(Window), new PropertyMetadata(WindowCloseBehavior.Close));

        /// <summary>Khi cửa sổ này thật sự đóng thì tắt luôn ứng dụng (<see cref="Application.Shutdown()"/>). Mặc định <see langword="false"/>.</summary>
        public bool ShutdownOnClose
        {
            get => (bool)GetValue(ShutdownOnCloseProperty);
            set => SetValue(ShutdownOnCloseProperty, value);
        }
        public static readonly DependencyProperty ShutdownOnCloseProperty = DependencyProperty.Register(nameof(ShutdownOnClose), typeof(bool),
            typeof(Window), new PropertyMetadata(false));

        /// <summary>Thu nhỏ (nút _ hoặc Win+Down) thì ẩn cửa sổ và hiện biểu tượng khay. Mặc định <see langword="false"/>.</summary>
        public bool MinimizeToTray
        {
            get => (bool)GetValue(MinimizeToTrayProperty);
            set => SetValue(MinimizeToTrayProperty, value);
        }
        public static readonly DependencyProperty MinimizeToTrayProperty = DependencyProperty.Register(nameof(MinimizeToTray), typeof(bool),
            typeof(Window), new PropertyMetadata(false));

        /// <summary>
        /// Luôn hiện biểu tượng khay (kể cả khi cửa sổ đang mở). Mặc định <see langword="false"/>: chỉ hiện khi cửa sổ đã ẩn xuống khay.
        /// </summary>
        public bool AlwaysShowTrayIcon
        {
            get => (bool)GetValue(AlwaysShowTrayIconProperty);
            set => SetValue(AlwaysShowTrayIconProperty, value);
        }
        public static readonly DependencyProperty AlwaysShowTrayIconProperty = DependencyProperty.Register(nameof(AlwaysShowTrayIcon), typeof(bool),
            typeof(Window), new PropertyMetadata(false, (d, _) => ((Window)d).UpdateTrayIconVisibility()));

        /// <summary>
        /// Biểu tượng khay tuỳ chỉnh. <see langword="null"/> (mặc định) = thư viện tự tạo khi cần (<see cref="DefaultTrayIcon"/>):
        /// biểu tượng & tooltip theo cửa sổ, menu Open/Exit.
        /// </summary>
        public Controls.TrayIcon? TrayIcon
        {
            get => (Controls.TrayIcon?)GetValue(TrayIconProperty);
            set => SetValue(TrayIconProperty, value);
        }
        public static readonly DependencyProperty TrayIconProperty = DependencyProperty.Register(nameof(TrayIcon), typeof(Controls.TrayIcon),
            typeof(Window), new PropertyMetadata(null, (d, e) => ((Window)d).OnTrayIconChanged((Controls.TrayIcon?)e.OldValue, (Controls.TrayIcon?)e.NewValue)));

        private static readonly DependencyPropertyKey IsInTrayPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsInTray), typeof(bool),
            typeof(Window), new PropertyMetadata(false));
        public static readonly DependencyProperty IsInTrayProperty = IsInTrayPropertyKey.DependencyProperty;
        /// <summary>Cửa sổ đang ẩn xuống khay (chỉ đọc).</summary>
        public bool IsInTray => (bool)GetValue(IsInTrayProperty);

        /// <summary>TrayIcon mặc định của thư viện (tạo khi cần). Có thể chỉnh trực tiếp, ví dụ đổi chữ menu hoặc thêm mục vào DefaultMenu.</summary>
        public Controls.TrayIcon DefaultTrayIcon => _defaultTrayIcon ??= CreateDefaultTrayIcon();

        /// <summary>Biểu tượng khay đang dùng: <see cref="TrayIcon"/> nếu có, ngược lại <see cref="DefaultTrayIcon"/>.</summary>
        public Controls.TrayIcon ActualTrayIcon => TrayIcon ?? DefaultTrayIcon;

        /// <summary>
        /// <see langword="true"/> trong lúc đóng thật (ExitApplication / ForceClose / ứng dụng tắt / CloseBehavior = Close).
        /// Trong handler <see cref="System.Windows.Window.Closing"/>: <see langword="false"/> nghĩa là lần "đóng" này sẽ chỉ ẩn/thu nhỏ.
        /// </summary>
        public bool IsClosingForReal { get; private set; }

        /// <summary>Đang thoát ứng dụng qua <see cref="ExitApplication"/>.</summary>
        public bool IsExiting { get; private set; }

        // ---------------------------------------------------------------------------------------------------
        // API
        // ---------------------------------------------------------------------------------------------------

        /// <summary>Ẩn cửa sổ và hiện biểu tượng ở khay.</summary>
        public void HideToTray()
        {
            SetValue(IsInTrayPropertyKey, true);
            UpdateTrayIconVisibility(); // tạo TrayIcon mặc định nếu chưa có và hiện nó
            Hide();
            // Báo cho ứng dụng: có thể hiện balloon "Ứng dụng vẫn chạy ở khay" trong handler này.
            RaiseEvent(new RoutedEventArgs(HiddenToTrayEvent, this));
        }

        /// <summary>Hiện lại cửa sổ từ khay (khôi phục trạng thái trước khi thu nhỏ) và kích hoạt nó.</summary>
        public void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized) { WindowState = _restoreState; }
            Activate();
            bool top = Topmost;
            Topmost = true;
            Topmost = top;
            Focus();
            SetValue(IsInTrayPropertyKey, false);
            UpdateTrayIconVisibility();
        }

        /// <summary>Thoát thật ứng dụng (bỏ qua <see cref="CloseBehavior"/>): gọi <see cref="Application.Shutdown()"/>.</summary>
        public void ExitApplication()
        {
            IsExiting = true;
            if (Application.Current is { } app) { app.Shutdown(); }
            else { ForceClose(); }
        }

        /// <summary>Đóng thật cửa sổ này (bỏ qua <see cref="CloseBehavior"/>), vẫn phát Closing và vẫn có thể bị huỷ bởi handler.</summary>
        public void ForceClose()
        {
            _forceClose = true;
            Close();
        }

        public static readonly RoutedEvent HiddenToTrayEvent = EventManager.RegisterRoutedEvent(nameof(HiddenToTray), RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(Window));
        /// <summary>Cửa sổ vừa ẩn xuống khay.</summary>
        public event RoutedEventHandler HiddenToTray { add => AddHandler(HiddenToTrayEvent, value); remove => RemoveHandler(HiddenToTrayEvent, value); }

        // ---------------------------------------------------------------------------------------------------
        // Đóng / thu nhỏ
        // ---------------------------------------------------------------------------------------------------

        /// <inheritdoc />
        protected override void OnClosing(CancelEventArgs e)
        {
            // Xác định trước lần đóng này là "thật" hay "ẩn" để handler Closing của người dùng đọc được IsClosingForReal.
            IsClosingForReal = _forceClose || IsExiting || IsApplicationShuttingDown() || CloseBehavior == WindowCloseBehavior.Close;

            base.OnClosing(e); // phát sự kiện Closing (người dùng có thể đặt e.Cancel = true)

            if (e.Cancel)
            {
                // Người dùng huỷ: giữ nguyên cửa sổ, reset cờ để lần sau xét lại từ đầu.
                _forceClose = false;
                IsExiting = false;
                IsClosingForReal = false;
                return;
            }

            if (IsClosingForReal) { return; }

            // Không đóng: huỷ và chuyển sang ẩn/thu nhỏ theo CloseBehavior.
            e.Cancel = true;
            IsClosingForReal = false;
            // Hoãn sang lượt sau của Dispatcher: WPF không cho đổi Visibility/trạng thái khi cửa sổ còn đang trong Closing.
            WindowCloseBehavior behavior = CloseBehavior;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (behavior == WindowCloseBehavior.HideToTray) { HideToTray(); }
                else { WindowState = WindowState.Minimized; }
            }));
        }

        /// <inheritdoc />
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            // Cửa sổ đã đóng thật → gỡ biểu tượng khay (tránh biểu tượng "ma").
            _defaultTrayIcon?.Dispose();
            TrayIcon?.Dispose();

            if (ShutdownOnClose && Application.Current is { } app && !IsApplicationShuttingDown()) { app.Shutdown(); }
        }

        /// <summary>Gọi từ OnStateChanged của Window.cs: ghi nhớ trạng thái để khôi phục, và thu nhỏ xuống khay nếu bật.</summary>
        private void HandleTrayStateChanged()
        {
            if (WindowState != WindowState.Minimized)
            {
                _restoreState = WindowState;
                return;
            }
            if (MinimizeToTray && !IsInTray) { HideToTray(); }
        }

        /// <summary>
        /// WPF không công khai trạng thái "đang Shutdown"; trong lúc Application.Shutdown, cửa sổ bị đóng và e.Cancel bị bỏ qua,
        /// nên phải nhận biết để không ẩn xuống khay vô ích. Đọc thuộc tính nội bộ Application.IsShuttingDown (an toàn nếu không có).
        /// </summary>
        private static bool IsApplicationShuttingDown()
        {
            if (Application.Current is null) { return false; }
            if (Application.Current.Dispatcher.HasShutdownStarted) { return true; }
            try
            {
                PropertyInfo? prop = typeof(Application).GetProperty("IsShuttingDown", BindingFlags.NonPublic | BindingFlags.Static);
                return prop?.GetValue(null) is true;
            }
            catch
            {
                return false;
            }
        }

        // ---------------------------------------------------------------------------------------------------
        // TrayIcon
        // ---------------------------------------------------------------------------------------------------

        private Controls.TrayIcon CreateDefaultTrayIcon()
        {
            var icon = new Controls.TrayIcon { Visibility = Visibility.Collapsed };
            AttachTrayIcon(icon);
            return icon;
        }

        private void OnTrayIconChanged(Controls.TrayIcon? oldIcon, Controls.TrayIcon? newIcon)
        {
            if (oldIcon is not null)
            {
                oldIcon.Hide();
                if (ReferenceEquals(_logicalTrayIcon, oldIcon)) { RemoveLogicalChild(oldIcon); _logicalTrayIcon = null; }
            }
            if (newIcon is not null)
            {
                // Có TrayIcon tuỳ chỉnh → bỏ TrayIcon mặc định (nếu đã tạo).
                if (_defaultTrayIcon is not null)
                {
                    if (ReferenceEquals(_logicalTrayIcon, _defaultTrayIcon)) { RemoveLogicalChild(_defaultTrayIcon); _logicalTrayIcon = null; }
                    _defaultTrayIcon.Dispose();
                    _defaultTrayIcon = null;
                }
                AttachTrayIcon(newIcon);
            }
            UpdateTrayIconVisibility();
        }

        private void AttachTrayIcon(Controls.TrayIcon icon)
        {
            icon.OwnerWindow = this;
            // Tooltip / biểu tượng lấy theo cửa sổ nếu người dùng chưa tự đặt.
            if (icon.ReadLocalValue(Controls.TrayIcon.ToolTipTextProperty) == DependencyProperty.UnsetValue)
            {
                icon.SetBinding(Controls.TrayIcon.ToolTipTextProperty, new Binding(nameof(Title)) { Source = this });
            }
            if (icon.ReadLocalValue(Controls.TrayIcon.IconProperty) == DependencyProperty.UnsetValue)
            {
                icon.SetBinding(Controls.TrayIcon.IconProperty, new Binding(nameof(Icon)) { Source = this });
            }
            // Đưa vào cây logic: DataContext/tài nguyên kế thừa, RoutedCommand từ menu khay đi lên tới cửa sổ.
            if (icon.Parent is null)
            {
                AddLogicalChild(icon);
                _logicalTrayIcon = icon;
            }
            UpdateTrayIconVisibility(icon);
        }

        private void UpdateTrayIconVisibility() => UpdateTrayIconVisibility(TrayIcon ?? _defaultTrayIcon);

        private void UpdateTrayIconVisibility(Controls.TrayIcon? icon)
        {
            if (icon is null)
            {
                // Chưa có biểu tượng: chỉ tạo mặc định khi thật sự cần hiện.
                if (!AlwaysShowTrayIcon && !IsInTray) { return; }
                icon = DefaultTrayIcon;
            }
            bool show = AlwaysShowTrayIcon || IsInTray;
            icon.SetCurrentValue(VisibilityProperty, show ? Visibility.Visible : Visibility.Collapsed);
        }
    }
}
