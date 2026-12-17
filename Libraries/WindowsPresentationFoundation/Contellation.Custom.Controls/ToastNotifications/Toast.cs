using Contellation.Custom.Enums.Control;
using Contellation.Custom.Enums.Interactivity;
using Contellation.Custom.Extensions.Inputs.Commands;
using Contellation.Custom.Helpers;
using Contellation.Custom.Helpers.Control;
using Contellation.Custom.Interactivities.Layouts;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    /*
        Toast — thông báo nổi tự đóng (rà soát & sửa lại bản đầu tiên, chuyển từ "Growl").

        Lỗi đã sửa so với bản đầu:
          - Không biên dịch được (ToastInfo thiếu using ToastType; "ScrollViewer" trỏ nhầm lớp mới của thư viện).
          - Toast.xaml dùng toàn khoá không tồn tại trong thư viện (ThirdlyRegionBrush, EffectShadow2, TextBlockDefault,
            ButtonCustom, *Geometry, BehaviorXY400, SecondaryTextBrush) và xmlns System.Windows.Interactivity (thư viện ngoài,
            không tham chiếu) → lỗi XAML/StaticResource lúc chạy. Nay dùng khoá chủ đề + icons:Icon Kind.
          - Toast.xaml chưa được merge vào Generic/Contellation.xaml và Toast/ToastWindow thiếu DefaultStyleKey → không có template.
          - OnApplyTemplate ném Exception() trống khi template thiếu part → nay bỏ qua part thiếu.
          - Timer không dừng khi Toast bị xoá bằng Clear() → rò rỉ DispatcherTimer chạy mãi; nay dừng ở Unloaded.
          - Close() gọi nhiều lần (bấm đóng + hết giờ) chạy chồng animation → nay có cờ _isClosing.
          - Di chuột vào Toast đặt lại bộ đếm về 0 → nay chỉ TẠM DỪNG (rời chuột chạy tiếp phần còn lại).
          - Show() khi Application.Current == null → NullReference; gọi từ luồng nền → nay chuyển về Dispatcher đúng.
          - Host mặc định chỉ tìm ui:Window (WindowHelper.GetActiveWindow) → cửa sổ WPF thường không hiện được Toast;
            và chỉ tạo một panel cho cửa sổ đầu tiên → Toast của cửa sổ khác hiện nhầm chỗ. Nay mỗi cửa sổ một host.
          - Gỡ host tự tạo dùng cửa sổ đang hoạt động lúc gỡ (có thể là cửa sổ khác) → nay gỡ đúng adorner chứa panel.
          - ContextMenu "xoá tất cả" có MenuItem không có Header (dòng trống) → nay có chữ (Toast.ClearAllText).
          - Token chưa đăng ký → Toast bị bỏ im lặng; nay rơi về host mặc định.
          - FluidMoveBehavior lấy từ tài nguyên dùng chung (một Behavior không gắn được vào nhiều panel) → nay tạo mới mỗi panel.
          - ToastWindow đặt Top = 0 thay vì đỉnh vùng làm việc; Width chưa có khi style chưa áp dụng → Left = NaN.

        Thêm cho tiện dùng: Title, nút hành động (ActionText + Action/ActionCommand), Duration (TimeSpan), vị trí
        (ToastPosition), giới hạn số Toast (MaxCount, quá thì đóng cái cũ nhất), thanh đếm ngược, Close() public,
        sự kiện Closed, Show(...) một dòng, In_ToastService/ToastService cho MVVM.
    */
    [TemplatePart(Name = ElementPanelMore, Type = typeof(Panel))]
    [TemplatePart(Name = ElementGridMain, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = ElementButtonClose, Type = typeof(ButtonBase))]
    [TemplatePart(Name = ElementButtonAction, Type = typeof(ButtonBase))]
    public class Toast : Control
    {
        private const string ElementPanelMore = "PART_PanelMore";
        private const string ElementGridMain = "PART_GridMain";
        private const string ElementButtonClose = "PART_ButtonClose";
        // Thêm: nút hành động tuỳ chọn.
        private const string ElementButtonAction = "PART_ButtonAction";
        private const int MinWaitTime = 2;
        // Thêm: nhịp đếm 100 ms (thay vì 1 s) để tạm dừng khi rê chuột chính xác hơn và thanh đếm ngược chạy mượt.
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): TickInterval → _tickInterval. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly TimeSpan _tickInterval = TimeSpan.FromMilliseconds(100);

        #region Cấu hình tĩnh

        // Thêm: số Toast tối đa trên một host; vượt quá thì đóng Toast cũ nhất (trừ Toast hỏi Ask). <= 0 = không giới hạn.
        /// <summary>Số Toast tối đa mỗi host (mặc định 5; &lt;= 0 = không giới hạn).</summary>
        public static int MaxCount { get; set; } = 5;

        // Thêm: vị trí mặc định cho host tự tạo (trong cửa sổ và toàn màn hình).
        /// <summary>Vị trí mặc định của host tự tạo.</summary>
        public static ToastPosition DefaultPosition { get; set; } = ToastPosition.TopRight;

        // Thêm: chữ của mục menu chuột phải "đóng tất cả" (trước đây MenuItem không có Header).
        public static string ClearAllText { get; set; } = "Đóng tất cả";

        #endregion

        #region Thuộc tính đính kèm cho panel host

        // Thêm: tên mới dễ hiểu cho GrowlParent — đánh dấu panel làm host mặc định (Toast.Show không token sẽ hiện ở đây).
        public static readonly DependencyProperty IsDefaultHostProperty = DependencyProperty.RegisterAttached(
            "IsDefaultHost", typeof(bool), typeof(Toast), new PropertyMetadata(false, OnIsDefaultHostChanged));

        public static void SetIsDefaultHost(DependencyObject element, bool value) => element.SetValue(IsDefaultHostProperty, value);

        public static bool GetIsDefaultHost(DependencyObject element) => (bool)element.GetValue(IsDefaultHostProperty);

        // Giữ để tương thích: tên cũ (mang từ "Growl") → chuyển sang IsDefaultHost theo quy ước đặt tên.
        [Obsolete("Dùng Toast.IsDefaultHost.")]
        public static readonly DependencyProperty GrowlParentProperty = IsDefaultHostProperty;

        [Obsolete("Dùng Toast.SetIsDefaultHost.")]
        public static void SetGrowlParent(DependencyObject element, bool value) => SetIsDefaultHost(element, value);

        [Obsolete("Dùng Toast.GetIsDefaultHost.")]
        public static bool GetGrowlParent(DependencyObject element) => GetIsDefaultHost(element);

        private static void OnIsDefaultHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue && d is Panel panel)
            {
                ToastPanel = panel;
                InitToastPanel(panel);
            }
            // Thêm: tắt cờ thì không còn là host mặc định (trước đây không xử lý → vẫn nhận Toast).
            else if (!(bool)e.NewValue && ReferenceEquals(ToastPanel, d))
            {
                ToastPanel = null;
            }
        }

        public static readonly DependencyProperty ShowModeProperty = DependencyProperty.RegisterAttached(
            "ShowMode", typeof(ToastShowMode), typeof(Toast),
            new FrameworkPropertyMetadata(default(ToastShowMode), FrameworkPropertyMetadataOptions.Inherits));

        public static void SetShowMode(DependencyObject element, ToastShowMode value) => element.SetValue(ShowModeProperty, value);

        public static ToastShowMode GetShowMode(DependencyObject element) => (ToastShowMode)element.GetValue(ShowModeProperty);

        /// <summary>Đăng ký panel làm host theo token: <c>&lt;StackPanel ui:Toast.Token="Main"/&gt;</c>.</summary>
        public static readonly DependencyProperty TokenProperty = DependencyProperty.RegisterAttached(
            "Token", typeof(string), typeof(Toast), new PropertyMetadata(default(string), OnTokenChanged));

        public static void SetToken(DependencyObject element, string value) => element.SetValue(TokenProperty, value);

        public static string GetToken(DependencyObject element) => (string)element.GetValue(TokenProperty);

        private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Panel panel) return;
            // Sửa: đổi token (A → B) trước đây để lại đăng ký A trỏ tới panel → nay gỡ token cũ trước.
            if (e.OldValue is string oldToken && !string.IsNullOrEmpty(oldToken)) Unregister(oldToken, panel);
            if (e.NewValue is string newToken && !string.IsNullOrEmpty(newToken)) Register(newToken, panel);
        }

        private static readonly DependencyProperty IsCreatedAutomaticallyProperty = DependencyProperty.RegisterAttached(
            "IsCreatedAutomatically", typeof(bool), typeof(Toast), new PropertyMetadata(false));

        private static void SetIsCreatedAutomatically(DependencyObject element, bool value) => element.SetValue(IsCreatedAutomaticallyProperty, value);

        private static bool GetIsCreatedAutomatically(DependencyObject element) => (bool)element.GetValue(IsCreatedAutomaticallyProperty);

        // Thêm: host tự tạo được lưu trên chính cửa sổ (mỗi cửa sổ một host) thay vì một biến tĩnh dùng chung.
        private static readonly DependencyProperty AutoHostPanelProperty = DependencyProperty.RegisterAttached(
            "AutoHostPanel", typeof(Panel), typeof(Toast), new PropertyMetadata(null));

        #endregion

        #region Thuộc tính phụ thuộc

        public static readonly DependencyProperty ShowDateTimeProperty = DependencyProperty.Register(
            nameof(ShowDateTime), typeof(bool), typeof(Toast), new PropertyMetadata(true));

        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            nameof(Message), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));

        // Thêm: tiêu đề.
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));

        public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
            nameof(Time), typeof(DateTime), typeof(Toast), new PropertyMetadata(default(DateTime), OnTimeChanged));

        // Thêm: định dạng giờ hiển thị (trước đây cố định "yyyy/MM/dd HH:mm:ss" trong template, dài và khó đổi).
        public static readonly DependencyProperty TimeFormatProperty = DependencyProperty.Register(
            nameof(TimeFormat), typeof(string), typeof(Toast), new PropertyMetadata("HH:mm:ss", OnTimeChanged));

        // Thêm (chỉ đọc): chuỗi giờ đã định dạng theo TimeFormat — template chỉ cần bind, không cần converter.
        private static readonly DependencyPropertyKey TimeTextPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(TimeText), typeof(string), typeof(Toast), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty TimeTextProperty = TimeTextPropertyKey.DependencyProperty;

        private static void OnTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var toast = (Toast)d;
            string text;
            // Định dạng sai (FormatException) thì rơi về mặc định thay vì làm hỏng Toast.
            try { text = toast.Time.ToString(string.IsNullOrEmpty(toast.TimeFormat) ? "HH:mm:ss" : toast.TimeFormat); }
            catch (FormatException) { text = toast.Time.ToString("HH:mm:ss"); }
            toast.SetValue(TimeTextPropertyKey, text);
        }

        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            nameof(Icon), typeof(Geometry), typeof(Toast), new PropertyMetadata(default(Geometry)));

        // Thêm: icon theo Kind của Contellation.Icons (quy ước thư viện). Style đặt mặc định theo Type; đặt local sẽ thắng.
        public static readonly DependencyProperty IconKindProperty = DependencyProperty.Register(
            nameof(IconKind), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));

        public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(
            nameof(IconBrush), typeof(Brush), typeof(Toast), new PropertyMetadata(default(Brush)));

        public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
            nameof(Type), typeof(ToastType), typeof(Toast), new PropertyMetadata(default(ToastType)));

        // Đổi internal → public: template bind {Binding CancelStr} không đọc được thuộc tính internal, và người dùng
        // tự viết template cũng cần truy cập.
        public static readonly DependencyProperty CancelStrProperty = DependencyProperty.Register(
            nameof(CancelStr), typeof(string), typeof(Toast), new PropertyMetadata("Huỷ"));

        public static readonly DependencyProperty ConfirmStrProperty = DependencyProperty.Register(
            nameof(ConfirmStr), typeof(string), typeof(Toast), new PropertyMetadata("Đồng ý"));

        // Thêm: trước là field riêng _showCloseButton/_staysOpen (không đặt được từ XAML/style) → nay là DP.
        public static readonly DependencyProperty ShowCloseButtonProperty = DependencyProperty.Register(
            nameof(ShowCloseButton), typeof(bool), typeof(Toast), new PropertyMetadata(true));

        public static readonly DependencyProperty StaysOpenProperty = DependencyProperty.Register(
            nameof(StaysOpen), typeof(bool), typeof(Toast), new PropertyMetadata(false));

        // Thêm: thời gian tự đóng.
        public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
            nameof(Duration), typeof(TimeSpan), typeof(Toast), new PropertyMetadata(TimeSpan.FromSeconds(6)));

        // Thêm: nút hành động.
        public static readonly DependencyProperty ActionTextProperty = DependencyProperty.Register(
            nameof(ActionText), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));

        public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(
            nameof(ActionCommand), typeof(ICommand), typeof(Toast), new PropertyMetadata(default(ICommand)));

        public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(
            nameof(ActionCommandParameter), typeof(object), typeof(Toast), new PropertyMetadata(default));

        // Thêm: bật/tắt thanh đếm ngược ở đáy Toast.
        public static readonly DependencyProperty ShowCountdownProperty = DependencyProperty.Register(
            nameof(ShowCountdown), typeof(bool), typeof(Toast), new PropertyMetadata(true));

        // Thêm (chỉ đọc): phần thời gian còn lại 1 → 0 cho thanh đếm ngược.
        private static readonly DependencyPropertyKey RemainingProgressPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(RemainingProgress), typeof(double), typeof(Toast), new PropertyMetadata(1d));

        public static readonly DependencyProperty RemainingProgressProperty = RemainingProgressPropertyKey.DependencyProperty;

        public ToastType Type { get => (ToastType)GetValue(TypeProperty); set => SetValue(TypeProperty, value); }

        public bool ShowDateTime { get => (bool)GetValue(ShowDateTimeProperty); set => SetValue(ShowDateTimeProperty, value); }

        public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

        public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

        public DateTime Time { get => (DateTime)GetValue(TimeProperty); set => SetValue(TimeProperty, value); }

        public string? TimeFormat { get => (string?)GetValue(TimeFormatProperty); set => SetValue(TimeFormatProperty, value); }

        public string TimeText => (string)GetValue(TimeTextProperty);

        public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

        public string? IconKind { get => (string?)GetValue(IconKindProperty); set => SetValue(IconKindProperty, value); }

        public Brush? IconBrush { get => (Brush?)GetValue(IconBrushProperty); set => SetValue(IconBrushProperty, value); }

        public string? CancelStr { get => (string?)GetValue(CancelStrProperty); set => SetValue(CancelStrProperty, value); }

        public string? ConfirmStr { get => (string?)GetValue(ConfirmStrProperty); set => SetValue(ConfirmStrProperty, value); }

        public bool ShowCloseButton { get => (bool)GetValue(ShowCloseButtonProperty); set => SetValue(ShowCloseButtonProperty, value); }

        public bool StaysOpen { get => (bool)GetValue(StaysOpenProperty); set => SetValue(StaysOpenProperty, value); }

        public TimeSpan Duration { get => (TimeSpan)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }

        public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }

        public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

        public object? ActionCommandParameter { get => GetValue(ActionCommandParameterProperty); set => SetValue(ActionCommandParameterProperty, value); }

        public bool ShowCountdown { get => (bool)GetValue(ShowCountdownProperty); set => SetValue(ShowCountdownProperty, value); }

        public double RemainingProgress => (double)GetValue(RemainingProgressProperty);

        #endregion

        /// <summary>Panel host mặc định toàn cục (đặt bởi Toast.IsDefaultHost). null = mỗi cửa sổ tự tạo host.</summary>
        public static Panel? ToastPanel { get; set; }

        // Thêm: sự kiện khi Toast đã đóng hẳn (sau animation), tham số = true nếu đóng bằng Đồng ý/hành động.
        /// <summary>Phát ra khi Toast đã đóng và bị gỡ khỏi host.</summary>
        public event EventHandler<bool>? Closed;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): s_toastWindow → _toastWindow, s_panels → _panels. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static ToastWindow? _toastWindow;
        // Đổi tên PanelDic → s_panels theo quy ước field tĩnh riêng (s_camelCase).
        private static readonly Dictionary<string, Panel> _panels = new();

        private Panel? _panelMore;
        private FrameworkElement? _gridMain;
        private ButtonBase? _buttonClose;
        private ButtonBase? _buttonAction;
        private DispatcherTimer? _timerClose;
        private TimeSpan _elapsed;
        private bool _isClosing;
        // Thêm: hướng trượt vào/ra (theo vị trí host) — trước đây luôn trượt từ phải.
        private ToastPosition _position = ToastPosition.TopRight;

        private Func<bool, bool>? ActionBeforeClose { get; set; }

        // Thêm: delegate cho nút hành động khi tạo từ ToastInfo.Action.
        private Action? ActionCallback { get; set; }

        // Thêm: DefaultStyleKey — thiếu dòng này WPF lấy style của Control → template trong Toast.xaml không được dùng.
        static Toast()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Toast), new FrameworkPropertyMetadata(typeof(Toast)));
        }

        public Toast()
        {
            CommandBindings.Add(new CommandBinding(ControlCommands.Close, (_, _) => Close(false)));
            CommandBindings.Add(new CommandBinding(ControlCommands.Cancel, (_, _) => Close(false)));
            CommandBindings.Add(new CommandBinding(ControlCommands.Confirm, (_, _) => Close(true)));
            // Thêm: dừng timer khi Toast rời cây (Clear(), đóng cửa sổ) để không rò rỉ DispatcherTimer.
            Unloaded += (_, _) => _timerClose?.Stop();
        }

        #region Đăng ký host

        public static void Register(string token, Panel panel)
        {
            if (string.IsNullOrEmpty(token) || panel == null) return;
            _panels[token] = panel;
            InitToastPanel(panel);
        }

        public static void Unregister(string token, Panel panel)
        {
            if (string.IsNullOrEmpty(token) || panel == null) return;
            if (_panels.TryGetValue(token, out var registered) && ReferenceEquals(registered, panel))
            {
                _panels.Remove(token);
                ResetToastPanel(panel);
            }
        }

        public static void Unregister(Panel panel)
        {
            if (panel == null) return;
            var first = _panels.FirstOrDefault(item => ReferenceEquals(panel, item.Value));
            if (!string.IsNullOrEmpty(first.Key))
            {
                _panels.Remove(first.Key);
                ResetToastPanel(panel);
            }
        }

        public static void Unregister(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            if (_panels.TryGetValue(token, out var panel))
            {
                _panels.Remove(token);
                ResetToastPanel(panel);
            }
        }

        // Gom 3 chỗ lặp code gỡ menu + behavior khi huỷ đăng ký.
        private static void ResetToastPanel(Panel panel)
        {
            panel.ContextMenu = null;
            panel.ClearValue(PanelElement.FluidMoveBehaviorProperty);
        }

        private static void InitToastPanel(Panel panel)
        {
            if (panel == null) return;

            // Sửa: MenuItem trước đây không có Header → mục menu trống.
            var menuItem = new MenuItem { Header = ClearAllText };
            menuItem.Click += (_, _) =>
            {
                foreach (var item in panel.Children.OfType<Toast>().ToList())
                {
                    item.Close(false);
                }
            };
            panel.ContextMenu = new ContextMenu { Items = { menuItem } };

            // Sửa: tạo FluidMoveBehavior mới cho mỗi panel (một Behavior chỉ gắn được vào một đối tượng) thay vì
            // lấy khoá "BehaviorXY400" vốn không tồn tại trong thư viện → các Toast còn lại trượt mượt khi một cái bị đóng.
            if (PanelElement.GetFluidMoveBehavior(panel) == null)
            {
                PanelElement.SetFluidMoveBehavior(panel, new FluidMoveBehavior
                {
                    AppliesTo = FluidMoveScope.Children,
                    Duration = new Duration(TimeSpan.FromMilliseconds(400)),
                    EaseX = new PowerEase { EasingMode = EasingMode.EaseInOut, Power = 3 },
                    EaseY = new PowerEase { EasingMode = EasingMode.EaseInOut, Power = 3 }
                });
            }
        }

        #endregion

        #region Mẫu & tương tác

        public override void OnApplyTemplate()
        {
            if (_buttonAction != null) _buttonAction.Click -= OnActionClick;

            base.OnApplyTemplate();

            _panelMore = GetTemplateChild(ElementPanelMore) as Panel;
            _gridMain = GetTemplateChild(ElementGridMain) as FrameworkElement;
            _buttonClose = GetTemplateChild(ElementButtonClose) as ButtonBase;
            _buttonAction = GetTemplateChild(ElementButtonAction) as ButtonBase;

            // Sửa: bỏ CheckNull() ném Exception() trống — template tự viết thiếu part vẫn chạy (chỉ mất tính năng tương ứng).
            if (_buttonAction != null) _buttonAction.Click += OnActionClick;
            if (_buttonClose != null) _buttonClose.Visibility = Visibility.Collapsed;

            Update();
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            // Nút đóng chỉ hiện khi rê chuột (giữ thiết kế gốc) và khi ShowCloseButton = true.
            if (_buttonClose != null) _buttonClose.Visibility = ShowCloseButton ? Visibility.Visible : Visibility.Collapsed;
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_buttonClose != null) _buttonClose.Visibility = Visibility.Collapsed;
        }

        private void OnActionClick(object sender, RoutedEventArgs e)
        {
            ActionCallback?.Invoke();
            if (ActionCommand?.CanExecute(ActionCommandParameter) == true) ActionCommand.Execute(ActionCommandParameter);
            Close(true);
        }

        private void Update()
        {
            if (DesignerHelper.IsInDesignMode) return;

            if (Type == ToastType.Ask && _panelMore != null)
            {
                _panelMore.IsEnabled = true;
                _panelMore.Visibility = Visibility.Visible;
            }

            // Trượt vào theo hướng của host (phải/trái/trên/dưới) + hiện dần.
            if (_gridMain != null)
            {
                var transform = new TranslateTransform();
                _gridMain.RenderTransform = transform;
                var (dx, dy) = GetSlideOffset();
                if (dx != 0)
                {
                    transform.X = dx;
                    transform.BeginAnimation(TranslateTransform.XProperty, AnimationHelper.CreateAnimation(0, 300));
                }
                if (dy != 0)
                {
                    transform.Y = dy;
                    transform.BeginAnimation(TranslateTransform.YProperty, AnimationHelper.CreateAnimation(0, 300));
                }
                _gridMain.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
            }

            if (!StaysOpen) StartTimer();
        }

        // Khoảng trượt theo vị trí: góc phải trượt từ phải, góc trái từ trái, giữa trượt theo chiều dọc. Tôn trọng FlowDirection.
        private (double X, double Y) GetSlideOffset()
        {
            var width = double.IsNaN(MaxWidth) || double.IsInfinity(MaxWidth) ? Math.Max(ActualWidth, 320) : MaxWidth;
            var sign = FlowDirection == FlowDirection.LeftToRight ? 1 : -1;
            return _position switch
            {
                ToastPosition.TopLeft or ToastPosition.BottomLeft => (-width * sign, 0),
                ToastPosition.TopCenter => (0, -40),
                ToastPosition.BottomCenter => (0, 40),
                _ => (width * sign, 0)
            };
        }

        private void StartTimer()
        {
            _timerClose?.Stop();
            _elapsed = TimeSpan.Zero;
            var duration = Duration <= TimeSpan.Zero ? TimeSpan.FromSeconds(MinWaitTime) : Duration;
            _timerClose = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = _tickInterval };
            _timerClose.Tick += (_, _) =>
            {
                // Sửa: rê chuột chỉ TẠM DỪNG đếm (trước đây đặt lại bộ đếm về 0).
                if (IsMouseOver || IsKeyboardFocusWithin) return;

                _elapsed += _tickInterval;
                SetValue(RemainingProgressPropertyKey, Math.Max(0, 1 - _elapsed.TotalMilliseconds / duration.TotalMilliseconds));
                if (_elapsed >= duration) Close(true, force: true);
            };
            _timerClose.Start();
        }

        /// <summary>Đóng Toast (có animation). Dùng khi giữ tham chiếu từ Toast.Show(...).</summary>
        public void Close() => Close(false, force: true);

        private void Close(bool invokeParam) => Close(invokeParam, force: false);

        // force = true: bỏ qua ActionBeforeClose (hết giờ / vượt MaxCount / Close() từ code).
        private void Close(bool invokeParam, bool force)
        {
            if (_isClosing) return;
            if (!force && ActionBeforeClose?.Invoke(invokeParam) == false) return;

            _isClosing = true;
            _timerClose?.Stop();

            if (_gridMain == null || !IsLoaded)
            {
                RemoveFromHost(invokeParam);
                return;
            }

            var transform = new TranslateTransform();
            _gridMain.RenderTransform = transform;
            var (dx, dy) = GetSlideOffset();
            var animation = AnimationHelper.CreateAnimation(dx != 0 ? dx : dy, 250);
            animation.Completed += (_, _) => RemoveFromHost(invokeParam);
            _gridMain.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(250)));
            transform.BeginAnimation(dx != 0 ? TranslateTransform.XProperty : TranslateTransform.YProperty, animation);
        }

        private void RemoveFromHost(bool result)
        {
            if (Parent is Panel panel)
            {
                panel.Children.Remove(this);

                if (_toastWindow != null && ReferenceEquals(_toastWindow.ToastPanel, panel))
                {
                    if (panel.Children.Count == 0)
                    {
                        _toastWindow.Close();
                        _toastWindow = null;
                    }
                }
                else if (panel.Children.Count == 0 && GetIsCreatedAutomatically(panel))
                {
                    // Host tự tạo trống → gỡ adorner để không giữ lớp phủ vô ích.
                    RemoveDefaultPanel(panel);
                }
            }

            Closed?.Invoke(this, result);
        }

        #endregion

        #region Hiển thị

        /// <summary>Hiện Toast một dòng: <c>Toast.Show("Đã lưu", ToastType.Success, "Thành công")</c>.</summary>
        public static Toast? Show(string message, ToastType type = ToastType.Info, string? title = null, TimeSpan? duration = null, string? token = null)
            => Show(new ToastInfo { Message = message, Type = type, Title = title, Duration = duration, Token = token });

        // Đổi private → public: cho phép hiện Toast với ToastInfo đầy đủ mà không phải qua Success/Info...
        /// <summary>Hiện Toast trong cửa sổ (host theo Token, hoặc host mặc định của cửa sổ đang hoạt động).</summary>
        public static Toast? Show(ToastInfo toastInfo)
        {
            if (toastInfo == null) throw new ArgumentNullException(nameof(toastInfo));
            return RunOnUi(toastInfo, () =>
            {
                var position = toastInfo.Position ?? DefaultPosition;
                Panel? panel = null;
                if (!string.IsNullOrEmpty(toastInfo.Token)) _panels.TryGetValue(toastInfo.Token!, out panel);
                // Sửa: token chưa đăng ký → rơi về host mặc định thay vì bỏ Toast im lặng.
                panel ??= ToastPanel ?? GetOrCreateDefaultPanel(position);
                if (panel == null) return null;

                var ctl = CreateToast(toastInfo, position);
                ShowInternal(panel, ctl);
                return ctl;
            });
        }

        /// <summary>Hiện Toast ở mức màn hình (cửa sổ Toast riêng, luôn trên cùng) — thấy được cả khi ứng dụng thu nhỏ.</summary>
        public static Toast? ShowGlobal(ToastInfo toastInfo)
        {
            if (toastInfo == null) throw new ArgumentNullException(nameof(toastInfo));
            return RunOnUi(toastInfo, () =>
            {
                var position = toastInfo.Position ?? DefaultPosition;
                if (_toastWindow == null)
                {
                    _toastWindow = new ToastWindow();
                    InitToastPanel(_toastWindow.ToastPanel);
                }
                _toastWindow.Init(position);
                SetShowMode(_toastWindow.ToastPanel, IsBottom(position) ? ToastShowMode.Append : ToastShowMode.Prepend);
                if (!_toastWindow.IsVisible) _toastWindow.Show();

                var ctl = CreateToast(toastInfo, position);
                ShowInternal(_toastWindow.ToastPanel, ctl);
                return ctl;
            });
        }

        // Thêm: chạy trên luồng UI (gọi được từ luồng nền / async) và chịu được Application.Current == null.
        private static Toast? RunOnUi(ToastInfo info, Func<Toast?> action)
        {
            var dispatcher = Application.Current?.Dispatcher ?? info.Dispatcher ?? Dispatcher.CurrentDispatcher;
            return dispatcher.CheckAccess() ? action() : dispatcher.Invoke(action);
        }

        // Gom hai đoạn tạo Toast trùng lặp của Show/ShowGlobal (bản cũ quên FlowDirection ở Show).
        private static Toast CreateToast(ToastInfo info, ToastPosition position)
        {
            ApplyTypeDefaults(info);
            var duration = info.Duration ?? TimeSpan.FromSeconds(Math.Max(info.WaitTime, MinWaitTime));
            var ctl = new Toast
            {
                Message = info.Message,
                Title = info.Title,
                Time = DateTime.Now,
                Type = info.Type,
                ShowDateTime = info.ShowDateTime,
                ConfirmStr = info.ConfirmStr,
                CancelStr = info.CancelStr,
                ActionBeforeClose = info.ActionBeforeClose,
                ActionCallback = info.Action,
                StaysOpen = info.StaysOpen ?? false,
                ShowCloseButton = info.ShowCloseButton ?? true,
                Duration = duration < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : duration,
                FlowDirection = info.FlowDirection,
                _position = position
            };

            // Chỉ đặt local khi có giá trị → còn lại để style chọn icon/màu theo Type (đổi theme vẫn đúng màu).
            var icon = FindResource<Geometry>(info.IconKey) ?? info.Icon;
            if (icon != null) ctl.Icon = icon;
            if (!string.IsNullOrEmpty(info.IconKind)) ctl.IconKind = info.IconKind;
            var brush = FindResource<Brush>(info.IconBrushKey) ?? info.IconBrush;
            if (brush != null) ctl.IconBrush = brush;
            if (!string.IsNullOrEmpty(info.ActionText)) ctl.ActionText = info.ActionText;
            if (info.ActionCommand != null) ctl.ActionCommand = info.ActionCommand;
            if (info.ActionCommandParameter != null) ctl.ActionCommandParameter = info.ActionCommandParameter;
            return ctl;
        }

        // Sửa: ResourceHelper.GetResource ném lỗi khi key null / Application.Current null → bọc an toàn.
        private static T? FindResource<T>(string? key) where T : class
            => string.IsNullOrEmpty(key) ? null : Application.Current?.TryFindResource(key) as T;

        private static void ShowInternal(Panel panel, Toast toast)
        {
            if (panel is null) return;

            if (GetShowMode(panel) == ToastShowMode.Prepend) panel.Children.Insert(0, toast);
            else panel.Children.Add(toast);

            EnforceMaxCount(panel);
        }

        // Thêm: giới hạn số Toast — đóng Toast cũ nhất (không đóng Toast hỏi Ask vì người dùng chưa trả lời).
        private static void EnforceMaxCount(Panel panel)
        {
            if (MaxCount <= 0) return;
            var alive = panel.Children.OfType<Toast>().Where(t => !t._isClosing).ToList();
            if (alive.Count <= MaxCount) return;

            // Prepend: cũ nhất ở cuối; Append: cũ nhất ở đầu.
            if (GetShowMode(panel) == ToastShowMode.Prepend) alive.Reverse();
            foreach (var old in alive.Where(t => t.Type != ToastType.Ask).Take(alive.Count - MaxCount).ToList())
            {
                old.Close(false, force: true);
            }
        }

        private static bool IsBottom(ToastPosition position)
            => position is ToastPosition.BottomLeft or ToastPosition.BottomRight or ToastPosition.BottomCenter;

        // Thêm: tìm cửa sổ đang hoạt động bất kỳ (không chỉ ui:Window), rơi về MainWindow.
        private static System.Windows.Window? GetActiveWindow()
        {
            var app = Application.Current;
            if (app == null) return null;
            return app.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive && w is not ToastWindow)
                   ?? app.MainWindow;
        }

        private static Panel? GetOrCreateDefaultPanel(ToastPosition position)
        {
            var window = GetActiveWindow();
            if (window == null) return null;

            if (window.GetValue(AutoHostPanelProperty) is Panel existing && VisualHelper.GetParent<Adorner>(existing) != null)
            {
                ApplyPosition(existing, position);
                return existing;
            }

            var layer = VisualHelper.GetChild<AdornerDecorator>(window)?.AdornerLayer
                        ?? (window.Content is Visual content ? AdornerLayer.GetAdornerLayer(content) : null);
            if (layer == null) return null;

            var panel = new StackPanel();
            InitToastPanel(panel);
            SetIsCreatedAutomatically(panel, true);

            // Giữ ScrollViewer cuộn quán tính của thư viện (IsPenetrating: vùng trống không chặn chuột của cửa sổ).
            var scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                IsInertiaEnabled = true,
                IsPenetrating = true,
                Content = panel
            };
            layer.Add(new AdornerContainer(layer) { Child = scrollViewer });
            window.SetValue(AutoHostPanelProperty, panel);
            ApplyPosition(panel, position);
            return panel;
        }

        // Thêm: căn host tự tạo theo vị trí; host dưới dùng Append để Toast mới nằm sát mép dưới.
        private static void ApplyPosition(Panel panel, ToastPosition position)
        {
            var horizontal = position switch
            {
                ToastPosition.TopLeft or ToastPosition.BottomLeft => HorizontalAlignment.Left,
                ToastPosition.TopCenter or ToastPosition.BottomCenter => HorizontalAlignment.Center,
                _ => HorizontalAlignment.Right
            };
            var vertical = IsBottom(position) ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            panel.VerticalAlignment = vertical;
            if (panel.Parent is FrameworkElement scrollViewer) scrollViewer.HorizontalAlignment = horizontal;
            SetShowMode(panel, IsBottom(position) ? ToastShowMode.Append : ToastShowMode.Prepend);
        }

        // Sửa: gỡ đúng adorner chứa panel (bản cũ tìm theo cửa sổ đang hoạt động lúc gỡ → có thể là cửa sổ khác).
        private static void RemoveDefaultPanel(Panel panel)
        {
            var adorner = VisualHelper.GetParent<Adorner>(panel);
            if (adorner != null && VisualTreeHelper.GetParent(adorner) is AdornerLayer layer)
            {
                layer.Remove(adorner);
            }
            if (ReferenceEquals(ToastPanel, panel)) ToastPanel = null;
            foreach (var window in Application.Current?.Windows.OfType<System.Windows.Window>() ?? Enumerable.Empty<System.Windows.Window>())
            {
                if (ReferenceEquals(window.GetValue(AutoHostPanelProperty), panel)) window.ClearValue(AutoHostPanelProperty);
            }
        }

        // Đổi: không còn ép IconKey/IconBrushKey về các khoá *Geometry không tồn tại; icon + màu theo Type do style lo.
        // Chỉ điền mặc định cho StaysOpen/ShowCloseButton khi người dùng để null.
        private static void ApplyTypeDefaults(ToastInfo info)
        {
            switch (info.Type)
            {
                case ToastType.Error:
                    info.StaysOpen ??= true;
                    break;
                case ToastType.Fatal:
                    info.StaysOpen ??= true;
                    info.ShowCloseButton ??= false;
                    break;
                case ToastType.Ask:
                    // Toast hỏi luôn giữ mở và không có nút đóng: phải trả lời Đồng ý/Huỷ.
                    info.StaysOpen = true;
                    info.ShowCloseButton = false;
                    break;
            }
        }

        private static ToastInfo WithType(ToastInfo info, ToastType type)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));
            info.Type = type;
            return info;
        }

        public static void Success(string message, string token = "") => Success(new ToastInfo { Message = message, Token = token });

        public static void Success(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Success));

        public static void SuccessGlobal(string message) => SuccessGlobal(new ToastInfo { Message = message });

        public static void SuccessGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Success));

        public static void Info(string message, string token = "") => Info(new ToastInfo { Message = message, Token = token });

        public static void Info(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Info));

        public static void InfoGlobal(string message) => InfoGlobal(new ToastInfo { Message = message });

        public static void InfoGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Info));

        public static void Warning(string message, string token = "") => Warning(new ToastInfo { Message = message, Token = token });

        public static void Warning(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Warning));

        public static void WarningGlobal(string message) => WarningGlobal(new ToastInfo { Message = message });

        public static void WarningGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Warning));

        public static void Error(string message, string token = "") => Error(new ToastInfo { Message = message, Token = token });

        public static void Error(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Error));

        public static void ErrorGlobal(string message) => ErrorGlobal(new ToastInfo { Message = message });

        public static void ErrorGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Error));

        public static void Fatal(string message, string token = "") => Fatal(new ToastInfo { Message = message, Token = token });

        public static void Fatal(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Fatal));

        public static void FatalGlobal(string message) => FatalGlobal(new ToastInfo { Message = message });

        public static void FatalGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Fatal));

        public static void Ask(string message, Func<bool, bool> actionBeforeClose, string token = "")
            => Ask(new ToastInfo { Message = message, ActionBeforeClose = actionBeforeClose, Token = token });

        public static void Ask(ToastInfo toastInfo) => Show(WithType(toastInfo, ToastType.Ask));

        public static void AskGlobal(string message, Func<bool, bool> actionBeforeClose)
            => AskGlobal(new ToastInfo { Message = message, ActionBeforeClose = actionBeforeClose });

        public static void AskGlobal(ToastInfo toastInfo) => ShowGlobal(WithType(toastInfo, ToastType.Ask));

        #endregion

        #region Xoá

        /// <summary>Đóng mọi Toast của host theo token (rỗng = host mặc định của cửa sổ đang hoạt động).</summary>
        public static void Clear(string token = "")
        {
            if (!string.IsNullOrEmpty(token))
            {
                if (_panels.TryGetValue(token, out var panel)) Clear(panel);
            }
            else
            {
                Clear(ToastPanel ?? GetActiveWindow()?.GetValue(AutoHostPanelProperty) as Panel);
            }
        }

        // Sửa: dừng timer của từng Toast trước khi xoá (bản cũ Children.Clear() để timer chạy mãi) và gỡ host tự tạo.
        private static void Clear(Panel? panel)
        {
            if (panel == null) return;
            foreach (var toast in panel.Children.OfType<Toast>()) toast._timerClose?.Stop();
            panel.Children.Clear();
            if (GetIsCreatedAutomatically(panel)) RemoveDefaultPanel(panel);
        }

        public static void ClearGlobal()
        {
            if (_toastWindow == null) return;
            Clear(_toastWindow.ToastPanel);
            _toastWindow.Close();
            _toastWindow = null;
        }

        #endregion
    }
}
