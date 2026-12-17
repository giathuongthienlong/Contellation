using Contellation.Custom.Controls.DateTimes.Scheduletimelines;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    // =====================================================================================================================
    // VIẾT LẠI (yêu cầu: "Scheduletimeline đang chậm và lag → mượt hơn, dễ dùng hơn; tích hợp TimeBar vào time line").
    //
    // Nguyên nhân lag của bản cũ (đo/đọc code):
    //  1. Mỗi lần kéo chuột (mỗi MouseMove) gọi RedrawGrid() 3 LẦN: gán LeftEdge → callback RedrawGrid, gán RightEdge → callback
    //     RedrawGrid, rồi gọi RedrawGrid() lần nữa. Lăn chuột/zoom cũng vậy.
    //  2. Mỗi RedrawGrid xoá sạch rồi TẠO LẠI toàn bộ cây phần tử: Border/StackPanel/TextBlock cho từng vạch thước, một Line cho từng
    //     đường lưới, rồi RedrawData tạo lại Border/Grid/TextBlock/Path cho MỌI công việc của MỌI dòng (kể cả dòng đã cuộn khuất),
    //     gắn lại lambda PreviewMouseDown cho từng công việc, Clone() brush, Geometry.Parse chuỗi cho từng mốc → hàng nghìn phần tử
    //     mới mỗi khung hình → Measure/Arrange toàn cây + GC liên tục.
    //  3. Gọi TextBlock.Measure() trong vòng lặp để đo chữ (mỗi lần là một lượt layout nhỏ).
    //  4. Lỗi treo: khi zoom sâu (< vài giây) majorMode = Seconds → minorMode = Mode.Minimum → ModeToSpan trả TimeSpan 0 → vòng
    //     while cộng 0 mãi → treo UI. Zoom quá xa (Year+1 = Mode.Maximum) cũng vậy.
    //  5. TimeBar là control riêng xếp dưới lịch (nhiều phần tử, tự có Storyboard), đồng bộ qua binding hai chiều → mỗi lần kéo lại
    //     kích hoạt thêm chuỗi cập nhật.
    //
    // Cách làm mới:
    //  - Ba phần tử tự vẽ bằng OnRender (DrawingContext): ScheduletimelineRuler (thước thời gian + thanh điều hướng TimeBar tích hợp),
    //    ScheduletimelineSurface (lưới + công việc + vạch Now/Selected), ScheduletimelineRowHeaders (tên dòng). Không tạo UIElement
    //    cho từng vạch/công việc → kéo/zoom chỉ là InvalidateVisual (WPF tự gộp về tối đa 1 lần vẽ mỗi khung hình).
    //  - Ảo hoá: chỉ vẽ các dòng đang thấy (theo VerticalOffset) và chỉ các công việc giao với vùng nhìn (tìm nhị phân theo Begin).
    //  - Bộ đệm: thông tin dòng/công việc (chiều cao, brush đã Freeze, FormattedText tên) chỉ dựng lại khi Data/Font/Foreground đổi;
    //    nhãn thước đệm theo chuỗi; vạch thước tính một lần cho mỗi (LeftEdge, RightEdge, độ rộng) rồi thước và lưới dùng chung.
    //  - Gán LeftEdge + RightEdge theo lô (SetVisibleRange) → một lần cập nhật thay vì ba.
    //  - Kẹp MinVisibleSpan/MaxVisibleSpan và chỉ dùng Mode hợp lệ → hết treo khi zoom sâu/xa.
    //  - TimeBar tích hợp vào thước (không còn control riêng xếp dưới): vạch SelectedTime giữa vùng nhìn, dải tổng quan (overview)
    //    ở đáy thước hiển thị toàn bộ khoảng có công việc + khung vùng đang nhìn; bấm/kéo trên dải để nhảy tới; bấm trên thước để
    //    đưa thời điểm đó về giữa. Cuộn/zoom thước và lịch luôn đồng bộ vì cùng một nguồn LeftEdge/RightEdge.
    // =====================================================================================================================
    [TemplatePart(Name = PartRuler, Type = typeof(ScheduletimelineRuler))]
    [TemplatePart(Name = PartSurface, Type = typeof(ScheduletimelineSurface))]
    [TemplatePart(Name = PartRowHeaders, Type = typeof(ScheduletimelineRowHeaders))]
    [TemplatePart(Name = PartVerticalScrollBar, Type = typeof(ScrollBar))]
    [TemplatePart(Name = ElementPopupInfo, Type = typeof(Popup))]
    [TemplatePart(Name = ElementCcInfo, Type = typeof(ContentControl))]
    // Sửa: thêm INotifyPropertyChanged — lớp đã có event PropertyChanged và template dùng DataTrigger trên IsNeedSidePanel/IsOnManipulate,
    // nhưng WPF chỉ lắng nghe PropertyChanged khi lớp khai báo interface này → trigger không bao giờ cập nhật.
    public class Scheduletimeline : Control, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        // Tên part mới (bản cũ: grid_Timeline, grid_MainGrid, stackPanel_*, scrollViewer_MainData, PART_TimeBar – không còn dùng).
        private const string PartRuler = "PART_Ruler";
        private const string PartSurface = "PART_Surface";
        private const string PartRowHeaders = "PART_RowHeaders";
        private const string PartVerticalScrollBar = "PART_VerticalScrollBar";
        // Giữ tên part popup cũ để template tuỳ biến cũ vẫn có popup.
        private const string ElementPopupInfo = "popup_info";
        private const string ElementCcInfo = "cc_info";

        private ScheduletimelineRuler? _ruler;
        private ScheduletimelineSurface? _surface;
        private ScheduletimelineRowHeaders? _rowHeaders;
        private ScrollBar? _verticalScrollBar;
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): popupInfo, ccInfo → _popupInfo, _ccInfo. Chỉ là private nên không ảnh hưởng API.
        private Popup? _popupInfo;
        private ContentControl? _ccInfo;

        // Thêm DefaultStyleKey: thiếu → không lấy được style/template trong Scheduletimeline.xaml khi chỉ merge theme.
        static Scheduletimeline()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Scheduletimeline), new FrameworkPropertyMetadata(typeof(Scheduletimeline)));
        }

        public Scheduletimeline()
        {
            Loaded += OnLoaded;
            // Sửa: giá trị mặc định LeftEdge/RightEdge/Now trong PropertyMetadata được tính MỘT lần lúc nạp kiểu (DateTime.Now tĩnh)
            // → control tạo sau đó vài giờ vẫn hiển thị khung giờ cũ. Gán lại theo thời điểm tạo control (SetCurrentValue: không đè binding/giá trị người dùng).
            var now = DateTime.Now;
            SetCurrentValue(NowProperty, now);
            _batchingEdges = true;
            SetCurrentValue(LeftEdgeProperty, now - TimeSpan.FromMinutes(10));
            SetCurrentValue(RightEdgeProperty, now + TimeSpan.FromMinutes(10));
            _batchingEdges = false;
        }

        // =============================================== Thuộc tính ===============================================

        /// <summary>true trong lúc người dùng đang kéo lịch/thước (template dùng để đổi nền thước).</summary>
        public bool IsOnManipulate { get; private set; }

        /// <summary>Có cột tên dòng bên trái không (có ít nhất một TimelinerItem có Name).</summary>
        public bool IsNeedSidePanel => Data?.IsNeedSidePanel ?? true;

        /// <summary>Dữ liệu: các dòng (TimelinerItem) và công việc (TimelinerJob). Sau khi sửa danh sách tại chỗ, gọi <see cref="Refresh"/>.</summary>
        public TimelinerData Data
        {
            get { return (TimelinerData)GetValue(DataProperty); }
            set { SetValue(DataProperty, value); }
        }
        public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(TimelinerData),
                typeof(Scheduletimeline), new PropertyMetadata(null, (d, _) => ((Scheduletimeline)d).Refresh()));

        /// <summary>Thời điểm "bây giờ" (vạch đỏ). Bind vào đồng hồ của ứng dụng; TrackNow = true thì vùng nhìn chạy theo.</summary>
        public DateTime Now
        {
            get { return (DateTime)GetValue(NowProperty); }
            set { SetValue(NowProperty, value); }
        }
        public static readonly DependencyProperty NowProperty = DependencyProperty.Register(nameof(Now), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now, OnNowChanged));
        private static void OnNowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var tl = (Scheduletimeline)d;
            var oldNow = (DateTime)e.OldValue;
            var newNow = (DateTime)e.NewValue;
            if (tl.TrackNow && oldNow != default && newNow != default)
            {
                // Dịch cả hai mép một lần (bản cũ gán lần lượt → vẽ lại 3 lần).
                var delta = newNow - oldNow;
                tl.SetVisibleRange(tl.LeftEdge + delta, tl.RightEdge + delta);
            }
            else tl.InvalidateView();
        }

        /// <summary>Mép trái vùng nhìn.</summary>
        public DateTime LeftEdge
        {
            get { return (DateTime)GetValue(LeftEdgeProperty); }
            set { SetValue(LeftEdgeProperty, value); }
        }
        public static readonly DependencyProperty LeftEdgeProperty = DependencyProperty.Register(nameof(LeftEdge), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now - TimeSpan.FromMinutes(10), OnEdgeChanged));

        /// <summary>Mép phải vùng nhìn.</summary>
        public DateTime RightEdge
        {
            get { return (DateTime)GetValue(RightEdgeProperty); }
            set { SetValue(RightEdgeProperty, value); }
        }
        // Giữ binding mặc định một chiều như cũ (đổi sang hai chiều sẽ làm hỏng binding tới thuộc tính chỉ đọc của ViewModel).
        // Kéo/zoom gán bằng SetCurrentValue nên binding không bị mất; muốn ViewModel nhận vùng nhìn thì đặt Mode=TwoWay.
        public static readonly DependencyProperty RightEdgeProperty = DependencyProperty.Register(nameof(RightEdge), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now + TimeSpan.FromMinutes(10), OnEdgeChanged));

        private bool _batchingEdges;
        private static void OnEdgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var tl = (Scheduletimeline)d;
            // Đang gán theo lô (SetVisibleRange) → để SetVisibleRange cập nhật một lần ở cuối.
            if (tl._batchingEdges) return;
            tl.OnViewChanged();
        }

        /// <summary>true: vùng nhìn trôi theo <see cref="Now"/>.</summary>
        public bool TrackNow
        {
            get { return (bool)GetValue(TrackNowProperty); }
            set { SetValue(TrackNowProperty, value); }
        }
        public static readonly DependencyProperty TrackNowProperty = DependencyProperty.Register(nameof(TrackNow), typeof(bool),
            typeof(Scheduletimeline), new PropertyMetadata(false));

        /// <summary>Template nội dung popup khi bấm vào công việc (null = ScheduletimelineJobPopupTemplate của thư viện).</summary>
        public DataTemplate DataTemplatePopup
        {
            get { return (DataTemplate)GetValue(DataTemplatePopupProperty); }
            set { SetValue(DataTemplatePopupProperty, value); }
        }
        public static readonly DependencyProperty DataTemplatePopupProperty = DependencyProperty.Register(nameof(DataTemplatePopup),
            typeof(DataTemplate), typeof(Scheduletimeline), new PropertyMetadata(null));

        /// <summary>
        /// Hiện phần TimeBar tích hợp trên thước: vạch thời điểm chọn (giữa vùng nhìn) + dải tổng quan có khung vùng nhìn (mặc định true).
        /// Tên giữ nguyên để tương thích; nay không còn là control TimeBar riêng nằm dưới lịch.
        /// </summary>
        public bool ShowTimeBar
        {
            get { return (bool)GetValue(ShowTimeBarProperty); }
            set { SetValue(ShowTimeBarProperty, value); }
        }
        public static readonly DependencyProperty ShowTimeBarProperty = DependencyProperty.Register(nameof(ShowTimeBar), typeof(bool),
            typeof(Scheduletimeline), new PropertyMetadata(true, (d, _) => ((Scheduletimeline)d).OnShowTimeBarChanged()));

        /// <summary>Thời điểm đang chọn = giữa vùng nhìn. Gán giá trị → lịch cuộn để thời điểm này nằm giữa. Mặc định binding hai chiều.</summary>
        public DateTime SelectedTime
        {
            get { return (DateTime)GetValue(SelectedTimeProperty); }
            set { SetValue(SelectedTimeProperty, value); }
        }
        public static readonly DependencyProperty SelectedTimeProperty = DependencyProperty.Register(nameof(SelectedTime), typeof(DateTime),
            typeof(Scheduletimeline), new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedTimeChanged));

        private bool _syncingSelectedTime;
        private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var tl = (Scheduletimeline)d;
            var oldValue = (DateTime)e.OldValue;
            var newValue = (DateTime)e.NewValue;
            if (!tl._syncingSelectedTime && newValue != default)
            {
                // Đưa thời điểm được chọn về giữa vùng nhìn, giữ nguyên độ rộng (một lần cập nhật).
                var half = TimeSpan.FromTicks((tl.RightEdge - tl.LeftEdge).Ticks / 2);
                tl._syncingSelectedTime = true;
                try { tl.SetVisibleRange(SafeAdd(newValue, -half.Ticks), SafeAdd(newValue, half.Ticks)); }
                finally { tl._syncingSelectedTime = false; }
            }
            tl.RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime>(oldValue, newValue, SelectedTimeChangedEvent));
        }

        /// <summary>Phát khi <see cref="SelectedTime"/> đổi (kéo thước/lịch, zoom hoặc gán từ code).</summary>
        public static readonly RoutedEvent SelectedTimeChangedEvent = EventManager.RegisterRoutedEvent(nameof(SelectedTimeChanged), RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<DateTime>), typeof(Scheduletimeline));

        public event RoutedPropertyChangedEventHandler<DateTime> SelectedTimeChanged
        {
            add => AddHandler(SelectedTimeChangedEvent, value);
            remove => RemoveHandler(SelectedTimeChangedEvent, value);
        }

        // ---- Thêm mới: giới hạn zoom (chống treo/tràn DateTime khi zoom quá sâu/quá xa) ----

        /// <summary>Độ rộng vùng nhìn nhỏ nhất (mặc định 2 giây).</summary>
        public TimeSpan MinVisibleSpan
        {
            get { return (TimeSpan)GetValue(MinVisibleSpanProperty); }
            set { SetValue(MinVisibleSpanProperty, value); }
        }
        public static readonly DependencyProperty MinVisibleSpanProperty = DependencyProperty.Register(nameof(MinVisibleSpan), typeof(TimeSpan),
            typeof(Scheduletimeline), new PropertyMetadata(TimeSpan.FromSeconds(2)));

        /// <summary>Độ rộng vùng nhìn lớn nhất (mặc định 100 năm).</summary>
        public TimeSpan MaxVisibleSpan
        {
            get { return (TimeSpan)GetValue(MaxVisibleSpanProperty); }
            set { SetValue(MaxVisibleSpanProperty, value); }
        }
        public static readonly DependencyProperty MaxVisibleSpanProperty = DependencyProperty.Register(nameof(MaxVisibleSpan), typeof(TimeSpan),
            typeof(Scheduletimeline), new PropertyMetadata(TimeSpan.FromDays(36525)));

        /// <summary>Mở popup thông tin khi bấm vào công việc (mặc định true). Tắt nếu chỉ muốn xử lý <see cref="JobClick"/>.</summary>
        public bool ShowJobPopup
        {
            get { return (bool)GetValue(ShowJobPopupProperty); }
            set { SetValue(ShowJobPopupProperty, value); }
        }
        public static readonly DependencyProperty ShowJobPopupProperty = DependencyProperty.Register(nameof(ShowJobPopup), typeof(bool),
            typeof(Scheduletimeline), new PropertyMetadata(true));

        // ---- Thêm mới: màu vẽ theo chủ đề (style mặc định gán DynamicResource; đổi theme → callback vẽ lại) ----

        /// <summary>Màu đường lưới/đường kẻ (mặc định SeparatorBrush).</summary>
        public Brush? GridLineBrush
        {
            get { return (Brush?)GetValue(GridLineBrushProperty); }
            set { SetValue(GridLineBrushProperty, value); }
        }
        public static readonly DependencyProperty GridLineBrushProperty = DependencyProperty.Register(nameof(GridLineBrush), typeof(Brush),
            typeof(Scheduletimeline), new PropertyMetadata(SystemColors.ActiveBorderBrush, OnVisualPropertyChanged));

        /// <summary>Màu vạch "bây giờ" (mặc định DangerBrush).</summary>
        public Brush? NowLineBrush
        {
            get { return (Brush?)GetValue(NowLineBrushProperty); }
            set { SetValue(NowLineBrushProperty, value); }
        }
        public static readonly DependencyProperty NowLineBrushProperty = DependencyProperty.Register(nameof(NowLineBrush), typeof(Brush),
            typeof(Scheduletimeline), new PropertyMetadata(Brushes.Red, OnVisualPropertyChanged));

        /// <summary>Màu vạch thời điểm chọn, dải tổng quan và viền công việc đang trỏ chuột (mặc định AccentBrush).</summary>
        public Brush? SelectionBrush
        {
            get { return (Brush?)GetValue(SelectionBrushProperty); }
            set { SetValue(SelectionBrushProperty, value); }
        }
        public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush),
            typeof(Scheduletimeline), new PropertyMetadata(SystemColors.HighlightBrush, OnVisualPropertyChanged));

        private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var tl = (Scheduletimeline)d;
            tl._penCache.Clear();
            tl.InvalidateView();
            tl._rowHeaders?.InvalidateVisual();
        }

        /// <summary>Bấm (không kéo) vào một công việc.</summary>
        public static readonly RoutedEvent JobClickEvent = EventManager.RegisterRoutedEvent(nameof(JobClick), RoutingStrategy.Bubble,
            typeof(EventHandler<TimelinerJobEventArgs>), typeof(Scheduletimeline));

        // Thêm mới: ứng dụng biết công việc nào được bấm (trước chỉ có popup).
        public event EventHandler<TimelinerJobEventArgs> JobClick
        {
            add => AddHandler(JobClickEvent, value);
            remove => RemoveHandler(JobClickEvent, value);
        }

        // =============================================== Template ===============================================

        public override void OnApplyTemplate()
        {
            if (_verticalScrollBar != null) _verticalScrollBar.Scroll -= OnVerticalScroll;
            if (_surface != null) _surface.SizeChanged -= OnSurfaceSizeChanged;
            base.OnApplyTemplate();

            _ruler = GetTemplateChild(PartRuler) as ScheduletimelineRuler;
            _surface = GetTemplateChild(PartSurface) as ScheduletimelineSurface;
            _rowHeaders = GetTemplateChild(PartRowHeaders) as ScheduletimelineRowHeaders;
            _verticalScrollBar = GetTemplateChild(PartVerticalScrollBar) as ScrollBar;
            _popupInfo = GetTemplateChild(ElementPopupInfo) as Popup;
            _ccInfo = GetTemplateChild(ElementCcInfo) as ContentControl;

            // Các phần tử tự vẽ lấy dữ liệu trực tiếp từ control (không binding từng giá trị → không có chi phí binding khi kéo).
            if (_ruler != null) _ruler.Owner = this;
            if (_surface != null) { _surface.Owner = this; _surface.SizeChanged += OnSurfaceSizeChanged; }
            if (_rowHeaders != null) _rowHeaders.Owner = this;
            if (_verticalScrollBar != null) _verticalScrollBar.Scroll += OnVerticalScroll;

            Refresh();
        }

        protected virtual void OnLoaded(object sender, RoutedEventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
            Refresh();
            // SelectedTime chưa được gán (mặc định) → lấy giữa vùng nhìn để vạch chọn hiển thị đúng chỗ.
            if (SelectedTime == default) { SyncSelectedTimeFromView(); }
        }

        // Font/màu chữ đổi → FormattedText đã đệm không còn đúng → dựng lại.
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == ForegroundProperty || e.Property == FontSizeProperty || e.Property == FontFamilyProperty
                || e.Property == FontWeightProperty || e.Property == FontStyleProperty || e.Property == FontStretchProperty)
            {
                _textCache.Clear();
                _tickCache = null;
                if (IsLoaded) Refresh();
            }
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            _textCache.Clear();
            _tickCache = null;
            Refresh();
        }

        // =============================================== API tiện dụng ===============================================

        /// <summary>Dựng lại bộ đệm dòng/công việc và vẽ lại. Gọi sau khi sửa Data.Items/Jobs tại chỗ (List không báo thay đổi).</summary>
        public void Refresh()
        {
            RebuildRows();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNeedSidePanel)));
            _rowHeaders?.InvalidateMeasure();
            _rowHeaders?.InvalidateVisual();
            _ruler?.InvalidateMeasure();
            UpdateScrollBar();
            InvalidateView();
        }

        /// <summary>Giữ cho tương thích: nay chỉ yêu cầu vẽ lại thước/lưới (rẻ).</summary>
        public void RedrawGrid() => InvalidateView();

        /// <summary>Giữ cho tương thích: dựng lại dữ liệu (= <see cref="Refresh"/>).</summary>
        public void RedrawData() => Refresh();

        /// <summary>Giữ cho tương thích: vẽ lại vạch Now/Selected (= vẽ lại vùng nhìn).</summary>
        public void RedrawNowMarker() => InvalidateView();

        /// <summary>Đặt vùng nhìn [begin, end] một lần (kẹp theo MinVisibleSpan/MaxVisibleSpan).</summary>
        public void ZoomTo(DateTime begin, DateTime end) => SetVisibleRange(begin, end);

        /// <summary>Cuộn để <paramref name="center"/> nằm giữa, giữ nguyên độ rộng vùng nhìn.</summary>
        public void ScrollTo(DateTime center) => SetCurrentValue(SelectedTimeProperty, center);

        /// <summary>Đưa "bây giờ" (<see cref="Now"/>) về giữa vùng nhìn.</summary>
        public void GoToNow() => ScrollTo(Now);

        /// <summary>Phóng to quanh giữa vùng nhìn (factor &lt; 1 thu hẹp khoảng thời gian, mặc định 0.8).</summary>
        public void ZoomIn(double factor = 0.8) => ZoomAround(0.5, factor);

        /// <summary>Thu nhỏ quanh giữa vùng nhìn (mặc định 1.25).</summary>
        public void ZoomOut(double factor = 1.25) => ZoomAround(0.5, factor);

        /// <summary>Vừa khít toàn bộ công việc (thêm lề 5%).</summary>
        public void ZoomToFit()
        {
            if (_dataBegin == null || _dataEnd == null) return;
            var span = _dataEnd.Value - _dataBegin.Value;
            var pad = TimeSpan.FromTicks(Math.Max(span.Ticks / 20, TimeSpan.FromMinutes(1).Ticks));
            SetVisibleRange(SafeAdd(_dataBegin.Value, -pad.Ticks), SafeAdd(_dataEnd.Value, pad.Ticks));
        }

        // =============================================== Vùng nhìn ===============================================

        /// <summary>Gán LeftEdge + RightEdge theo lô rồi cập nhật đúng một lần.</summary>
        internal void SetVisibleRange(DateTime left, DateTime right)
        {
            long min = Math.Max(TimeSpan.FromMilliseconds(1).Ticks, MinVisibleSpan.Ticks);
            long max = Math.Max(min, MaxVisibleSpan.Ticks);
            long span = right.Ticks - left.Ticks;
            if (span < min || span > max)
            {
                // Kẹp quanh tâm hiện tại của khoảng yêu cầu.
                long clamped = Math.Max(min, Math.Min(max, span));
                long center = left.Ticks + span / 2;
                left = new DateTime(Clamp(center - clamped / 2));
                right = new DateTime(Clamp(left.Ticks + clamped));
            }
            if (left == LeftEdge && right == RightEdge) return;

            _batchingEdges = true;
            try
            {
                SetCurrentValue(LeftEdgeProperty, left);
                SetCurrentValue(RightEdgeProperty, right);
            }
            finally { _batchingEdges = false; }
            OnViewChanged();
        }

        private void OnViewChanged()
        {
            InvalidateView();
            SyncSelectedTimeFromView();
        }

        /// <summary>Yêu cầu vẽ lại thước + vùng dữ liệu. WPF gộp nhiều lần gọi trong một khung hình thành một lần vẽ.</summary>
        internal void InvalidateView()
        {
            _ruler?.InvalidateVisual();
            _surface?.InvalidateVisual();
        }

        private void OnShowTimeBarChanged()
        {
            _ruler?.InvalidateMeasure();
            InvalidateView();
        }

        /// <summary>Cập nhật SelectedTime = giữa vùng nhìn (sau khi kéo/zoom lịch) mà không cuộn lại lịch.</summary>
        private void SyncSelectedTimeFromView()
        {
            if (_syncingSelectedTime) return;
            var center = LeftEdge + TimeSpan.FromTicks((RightEdge - LeftEdge).Ticks / 2);
            if (center == SelectedTime) return;
            _syncingSelectedTime = true;
            try { SetCurrentValue(SelectedTimeProperty, center); }
            finally { _syncingSelectedTime = false; }
        }

        private void ZoomAround(double weight, double factor)
        {
            if (factor <= 0 || double.IsNaN(factor)) return;
            long span = (RightEdge - LeftEdge).Ticks;
            double anchor = LeftEdge.Ticks + span * weight;
            double newSpan = span * factor;
            SetVisibleRange(new DateTime(Clamp((long)(anchor - newSpan * weight))), new DateTime(Clamp((long)(anchor + newSpan * (1 - weight)))));
        }

        internal static long Clamp(long ticks) => Math.Max(DateTime.MinValue.Ticks, Math.Min(DateTime.MaxValue.Ticks, ticks));

        internal static DateTime SafeAdd(DateTime t, long ticks)
            => new DateTime(Clamp(ticks > 0 && t.Ticks > DateTime.MaxValue.Ticks - ticks ? DateTime.MaxValue.Ticks
                                  : ticks < 0 && t.Ticks < DateTime.MinValue.Ticks - ticks ? DateTime.MinValue.Ticks
                                  : t.Ticks + ticks));

        /// <summary>Toạ độ x (theo độ rộng <paramref name="width"/>) của thời điểm <paramref name="t"/>.</summary>
        internal double TimeToX(DateTime t, double width)
        {
            double span = RightEdge.Ticks - LeftEdge.Ticks;
            return span <= 0 ? 0 : (t.Ticks - (double)LeftEdge.Ticks) / span * width;
        }

        /// <summary>Thời điểm tại toạ độ x.</summary>
        internal DateTime XToTime(double x, double width)
        {
            double span = RightEdge.Ticks - LeftEdge.Ticks;
            if (width <= 0) return LeftEdge;
            return new DateTime(Clamp((long)(LeftEdge.Ticks + x / width * span)));
        }

        // =============================================== Cuộn dọc ===============================================

        /// <summary>Độ lệch cuộn dọc hiện tại (px) của vùng dữ liệu và cột tên.</summary>
        internal double VerticalOffset { get; private set; }

        internal double TotalRowsHeight { get; private set; }

        private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs e) => UpdateScrollBar();

        private void OnVerticalScroll(object sender, ScrollEventArgs e) => SetVerticalOffset(e.NewValue);

        internal void SetVerticalOffset(double offset)
        {
            double viewport = _surface?.ActualHeight ?? 0;
            double max = Math.Max(0, TotalRowsHeight - viewport);
            offset = Math.Max(0, Math.Min(max, offset));
            if (offset == VerticalOffset) return;
            VerticalOffset = offset;
            if (_verticalScrollBar != null) _verticalScrollBar.Value = offset;
            _surface?.InvalidateVisual();
            _rowHeaders?.InvalidateVisual();
        }

        private void UpdateScrollBar()
        {
            double viewport = _surface?.ActualHeight ?? 0;
            double max = Math.Max(0, TotalRowsHeight - viewport);
            if (VerticalOffset > max) { VerticalOffset = max; _rowHeaders?.InvalidateVisual(); _surface?.InvalidateVisual(); }
            if (_verticalScrollBar == null) return;
            _verticalScrollBar.Minimum = 0;
            _verticalScrollBar.Maximum = max;
            _verticalScrollBar.ViewportSize = Math.Max(1, viewport);
            _verticalScrollBar.LargeChange = Math.Max(1, viewport * 0.9);
            _verticalScrollBar.SmallChange = Math.Max(1, LineHeight);
            _verticalScrollBar.Value = VerticalOffset;
            _verticalScrollBar.Visibility = max > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // =============================================== Bộ đệm dòng / công việc ===============================================

        internal sealed class JobInfo
        {
            public TimelinerJob Job = null!;
            public Brush Fill = null!;
            public Brush Stroke = null!;
            public FormattedText? Name;
            public FormattedText? Up;
            public FormattedText? Down;
        }

        internal sealed class RowInfo
        {
            public TimelinerItem Item = null!;
            public double Top;
            public double Height;
            public bool HasUp;
            public bool HasDown;
            public JobInfo[] Jobs = Array.Empty<JobInfo>();   // sắp theo Begin tăng dần
            public long MaxDurationTicks;                       // để tìm nhị phân công việc giao vùng nhìn
            public FormattedText? Name;
        }

        internal List<RowInfo> Rows { get; } = new List<RowInfo>();
        internal double LineHeight { get; private set; } = 16;
        internal double RowHeaderWidth { get; private set; }

        // Khoảng thời gian có dữ liệu + các khoảng có công việc đã gộp (dải tổng quan của TimeBar tích hợp).
        private DateTime? _dataBegin, _dataEnd;
        internal DateTime? DataBegin => _dataBegin;
        internal DateTime? DataEnd => _dataEnd;
        internal List<(long Begin, long End)> BusyRanges { get; } = new List<(long, long)>();

        private readonly Dictionary<Color, Brush> _stripedCache = new Dictionary<Color, Brush>();

        private void RebuildRows()
        {
            Rows.Clear();
            BusyRanges.Clear();
            _dataBegin = _dataEnd = null;
            LineHeight = MakeText("Ag").Height;
            double top = 0, headerWidth = 0;
            var all = new List<(long, long)>();

            var items = Data?.Items;
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null) continue;
                    // Sửa (giữ từ bản cũ): Jobs = null → bỏ qua thay vì NullReferenceException.
                    var jobs = (item.Jobs ?? new List<TimelinerJob>()).Where(j => j != null).OrderBy(j => j.Begin).ToList();
                    var row = new RowInfo
                    {
                        Item = item,
                        HasUp = jobs.Any(j => !string.IsNullOrEmpty(j.TextUp)),
                        HasDown = jobs.Any(j => !string.IsNullOrEmpty(j.TextDown)),
                        Name = string.IsNullOrEmpty(item.Name) ? null : MakeText(item.Name),
                    };
                    row.Height = 4 + (row.HasUp ? LineHeight : 0) + (LineHeight + 4) + (row.HasDown ? LineHeight : 0);
                    row.Top = top;
                    top += row.Height;
                    if (row.Name != null) headerWidth = Math.Max(headerWidth, row.Name.WidthIncludingTrailingWhitespace);

                    var infos = new JobInfo[jobs.Count];
                    long maxDur = 0;
                    for (int i = 0; i < jobs.Count; i++)
                    {
                        var job = jobs[i];
                        infos[i] = new JobInfo
                        {
                            Job = job,
                            Fill = GetJobFill(job),
                            Stroke = GetJobStroke(job),
                            Name = string.IsNullOrEmpty(job.Name) ? null : MakeText(job.Name),
                            Up = string.IsNullOrEmpty(job.TextUp) ? null : MakeText(job.TextUp),
                            Down = string.IsNullOrEmpty(job.TextDown) ? null : MakeText(job.TextDown),
                        };
                        long dur = Math.Max(0, job.End.Ticks - job.Begin.Ticks);
                        maxDur = Math.Max(maxDur, dur);
                        all.Add((job.Begin.Ticks, Math.Max(job.Begin.Ticks, job.End.Ticks)));
                        if (_dataBegin == null || job.Begin < _dataBegin) _dataBegin = job.Begin;
                        var end = job.End > job.Begin ? job.End : job.Begin;
                        if (_dataEnd == null || end > _dataEnd) _dataEnd = end;
                    }
                    row.Jobs = infos;
                    row.MaxDurationTicks = maxDur;
                    Rows.Add(row);
                }
            }

            TotalRowsHeight = top;
            RowHeaderWidth = headerWidth > 0 ? headerWidth + 12 : 0;

            // Gộp các khoảng chồng nhau → dải tổng quan vẽ ít hình chữ nhật.
            all.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            foreach (var r in all)
            {
                if (BusyRanges.Count > 0 && r.Item1 <= BusyRanges[^1].End)
                {
                    var last = BusyRanges[^1];
                    BusyRanges[^1] = (last.Begin, Math.Max(last.End, r.Item2));
                }
                else BusyRanges.Add(r);
            }
        }

        // Brush công việc: đóng băng một lần lúc dựng bộ đệm (bản cũ Clone() cho mỗi công việc ở MỖI lần vẽ).
        private Brush GetJobFill(TimelinerJob job)
        {
            var color = (job.Color as SolidColorBrush)?.Color ?? Colors.Gray; /* Sửa (giữ): brush không phải SolidColorBrush → màu xám thay vì InvalidCastException */
            if (!job.IsStripedColor) return Frozen(job.Color ?? Brushes.Gray);
            if (_stripedCache.TryGetValue(color, out var cached)) return cached;
            var striped = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                EndPoint = new Point(8, 8),
                SpreadMethod = GradientSpreadMethod.Repeat,
                GradientStops =
                {
                    new GradientStop(color, 0),
                    new GradientStop(color, 0.5),
                    new GradientStop(Colors.LightGray, 0.5),
                    new GradientStop(Colors.LightGray, 1),
                }
            };
            striped.Freeze();
            _stripedCache[color] = striped;
            return striped;
        }

        private Brush GetJobStroke(TimelinerJob job) => Frozen(job.Color ?? Brushes.Gray);

        private static Brush Frozen(Brush brush)
        {
            if (brush.IsFrozen) return brush;
            var clone = brush.Clone();
            if (clone.CanFreeze) clone.Freeze();
            return clone;
        }

        // =============================================== Chữ (FormattedText) ===============================================

        private readonly Dictionary<string, FormattedText> _textCache = new Dictionary<string, FormattedText>();

        /// <summary>FormattedText theo font/màu chữ của control, đệm theo chuỗi (nhãn thước lặp lại liên tục khi kéo).</summary>
        internal FormattedText GetText(string text)
        {
            if (_textCache.TryGetValue(text, out var ft)) return ft;
            if (_textCache.Count > 4000) _textCache.Clear();
            ft = MakeText(text);
            _textCache[text] = ft;
            return ft;
        }

        private FormattedText MakeText(string text)
        {
            double pixelsPerDip = 1;
            try { pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip; } catch { /* chưa có trong cây hiển thị */ }
            var brush = Foreground ?? Brushes.Black;
            if (!brush.IsFrozen && brush.CanFreeze) brush = brush.Clone();
            if (!brush.IsFrozen && brush.CanFreeze) brush.Freeze();
            return new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, brush, pixelsPerDip);
        }

        // =============================================== Bút vẽ ===============================================

        private readonly Dictionary<string, Pen> _penCache = new Dictionary<string, Pen>();

        /// <summary>Pen đóng băng dùng lại giữa các lần vẽ (bản cũ tạo Line + brush mới cho từng đường lưới).</summary>
        internal Pen GetPen(string key, Brush? brush, double thickness, bool dashed = false)
        {
            if (_penCache.TryGetValue(key, out var pen)) return pen;
            pen = new Pen(brush ?? Brushes.Gray, thickness);
            if (dashed) pen.DashStyle = new DashStyle(new double[] { 4, 2 }, 0);
            if (pen.CanFreeze) pen.Freeze();
            _penCache[key] = pen;
            return pen;
        }

        internal Pen GridPen => GetPen("grid", GridLineBrush, 1);
        internal Pen NowPen => GetPen("now", NowLineBrush, 1);
        internal Pen SelectedPen => GetPen("selected", SelectionBrush, 1, dashed: true);
        internal Pen HoverPen => GetPen("hover", SelectionBrush, 2);

        // =============================================== Vạch thước (dùng chung cho thước và lưới) ===============================================

        private TimelineTicks? _tickCache;

        /// <summary>Tính vạch chính/phụ cho vùng nhìn hiện tại; đệm theo (LeftEdge, RightEdge, độ rộng) → thước và lưới chỉ tính một lần/khung hình.</summary>
        internal TimelineTicks GetTicks(double width)
        {
            var c = _tickCache;
            if (c != null && c.Left == LeftEdge && c.Right == RightEdge && c.Width == width) return c;
            c = TimelineTicks.Compute(this, LeftEdge, RightEdge, width);
            _tickCache = c;
            return c;
        }

        // =============================================== Chuột / bàn phím ===============================================

        private enum DragMode { None, Pending, Pan, Navigator }
        private DragMode _drag;
        private Point _downPoint;
        private object? _downSource;
        private DateTime _downLeft, _downRight;

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            var src = e.OriginalSource;
            if (_ruler != null && ReferenceEquals(src, _ruler) && _ruler.IsInNavigator(e.GetPosition(_ruler)))
            {
                // TimeBar tích hợp: bấm/kéo trên dải tổng quan → nhảy vùng nhìn tới đó.
                _drag = DragMode.Navigator;
                _ruler.CaptureMouse();
                ScrollTo(_ruler.NavigatorXToTime(e.GetPosition(_ruler).X));
                e.Handled = true;
                return;
            }
            if ((_ruler != null && ReferenceEquals(src, _ruler)) || (_surface != null && ReferenceEquals(src, _surface)))
            {
                _drag = DragMode.Pending;
                _downPoint = e.GetPosition(this);
                _downSource = src;
                _downLeft = LeftEdge;
                _downRight = RightEdge;
                _lastDragY = _downPoint.Y;
                // Nhận phím (←/→/+/-/Home) sau khi bấm vào lịch.
                Focus();
                CaptureMouse();
                e.Handled = true;
            }
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (_drag == DragMode.None) return;
            if (e.LeftButton != MouseButtonState.Pressed) { EndDrag(); return; }

            if (_drag == DragMode.Navigator && _ruler != null)
            {
                ScrollTo(_ruler.NavigatorXToTime(e.GetPosition(_ruler).X));
                e.Handled = true;
                return;
            }

            var p = e.GetPosition(this);
            if (_drag == DragMode.Pending && Math.Abs(p.X - _downPoint.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(p.Y - _downPoint.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            if (_drag == DragMode.Pending)
            {
                _drag = DragMode.Pan;
                IsOnManipulate = true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOnManipulate)));
            }

            // Kéo ngang: dịch thời gian theo đúng số px đã kéo (tính từ mốc lúc nhấn → không tích luỹ sai số).
            double width = _surface?.ActualWidth > 0 ? _surface.ActualWidth : (_ruler?.ActualWidth ?? 0);
            if (width > 0)
            {
                double ticksPerPx = (_downRight.Ticks - _downLeft.Ticks) / width;
                long delta = (long)((_downPoint.X - p.X) * ticksPerPx);
                SetVisibleRange(SafeAdd(_downLeft, delta), SafeAdd(_downRight, delta));
            }
            // Kéo dọc trên vùng dữ liệu: cuộn dòng (tiện hơn phải tìm thanh cuộn).
            if (ReferenceEquals(_downSource, _surface)) SetVerticalOffset(VerticalOffset - (p.Y - _lastDragY));
            _lastDragY = p.Y;
            e.Handled = true;
        }
        private double _lastDragY;

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            if (_drag == DragMode.None) return;
            var mode = _drag;
            var source = _downSource;
            EndDrag();
            e.Handled = true;
            if (mode != DragMode.Pending) return;

            // Bấm (không kéo):
            if (_surface != null && ReferenceEquals(source, _surface))
            {
                var hit = _surface.HitTestJob(e.GetPosition(_surface));
                if (hit != null) OnJobClicked(hit.Value.Job, hit.Value.Item);
            }
            else if (_ruler != null && ReferenceEquals(source, _ruler))
            {
                // Bấm trên thước → đưa thời điểm đó về giữa (hành vi chọn thời điểm của TimeBar cũ).
                ScrollTo(XToTime(e.GetPosition(_ruler).X, _ruler.ActualWidth));
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_drag != DragMode.None && Mouse.Captured != this && Mouse.Captured != _ruler) EndDrag();
        }

        private void EndDrag()
        {
            var wasManipulating = IsOnManipulate;
            _drag = DragMode.None;
            _downSource = null;
            if (Mouse.Captured == this || (_ruler != null && Mouse.Captured == _ruler)) Mouse.Capture(null);
            if (wasManipulating)
            {
                IsOnManipulate = false;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOnManipulate)));
            }
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            // Giữ hành vi cũ: đang mở popup mà bấm vào lịch → đóng popup.
            if (_popupInfo?.IsOpen == true && e.ChangedButton == MouseButton.Left) _popupInfo.IsOpen = false;
            base.OnPreviewMouseDown(e);
        }

        protected virtual void OnJobClicked(TimelinerJob job, TimelinerItem? item)
        {
            var args = new TimelinerJobEventArgs(JobClickEvent, this, job, item);
            RaiseEvent(args);
            if (!ShowJobPopup || args.SuppressPopup || _popupInfo == null || _ccInfo == null) return;
            // Sửa (giữ): khoá "defaultTemplate" cũ không tồn tại → mặc định ScheduletimelineJobPopupTemplate.
            _ccInfo.ContentTemplate = DataTemplatePopup ?? TryFindResource("ScheduletimelineJobPopupTemplate") as DataTemplate;
            _ccInfo.Content = job;
            _popupInfo.IsOpen = true;
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            base.OnPreviewMouseWheel(e);
            if (e.Handled) return;
            var src = e.OriginalSource;
            // Lăn trên thanh cuộn dọc cũng cuộn dòng (ScrollBar tự nó không xử lý con lăn).
            bool onRows = (_rowHeaders != null && ReferenceEquals(src, _rowHeaders))
                || (_verticalScrollBar != null && src is DependencyObject dep && dep is Visual && _verticalScrollBar.IsAncestorOf(dep));
            bool onView = (_ruler != null && ReferenceEquals(src, _ruler)) || (_surface != null && ReferenceEquals(src, _surface));
            if (!onRows && !onView) return;

            // Shift + lăn hoặc lăn trên cột tên → cuộn dọc các dòng.
            if (onRows || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                SetVerticalOffset(VerticalOffset - e.Delta / 120.0 * (LineHeight + 8) * 3);
                e.Handled = true;
                return;
            }

            // Lăn → zoom quanh vị trí chuột (giữ hành vi cũ; Ctrl = nhanh hơn).
            double speed = Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? 0.2 : 0.1;
            var element = (FrameworkElement)src;
            double w = element.ActualWidth;
            double weight = w > 0 ? Math.Max(0, Math.Min(1, e.GetPosition(element).X / w)) : 0.5;
            ZoomAround(weight, e.Delta < 0 ? 1 + speed : 1 / (1 + speed));
            e.Handled = true;
        }

        // Thêm: điều khiển bằng bàn phím (trước không có).
        // ←/→ cuộn 10%, Ctrl+←/→ cuộn 50%, +/- zoom, Home = về Now, ↑/↓/PageUp/PageDown cuộn dòng.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled) return;
            long span = (RightEdge - LeftEdge).Ticks;
            bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
            switch (e.Key)
            {
                case Key.Left: { long d = -(long)(span * (ctrl ? 0.5 : 0.1)); SetVisibleRange(SafeAdd(LeftEdge, d), SafeAdd(RightEdge, d)); break; }
                case Key.Right: { long d = (long)(span * (ctrl ? 0.5 : 0.1)); SetVisibleRange(SafeAdd(LeftEdge, d), SafeAdd(RightEdge, d)); break; }
                case Key.Add: case Key.OemPlus: ZoomIn(); break;
                case Key.Subtract: case Key.OemMinus: ZoomOut(); break;
                case Key.Home: GoToNow(); break;
                case Key.Up: SetVerticalOffset(VerticalOffset - (LineHeight + 8)); break;
                case Key.Down: SetVerticalOffset(VerticalOffset + (LineHeight + 8)); break;
                case Key.PageUp: SetVerticalOffset(VerticalOffset - (_surface?.ActualHeight ?? 0) * 0.9); break;
                case Key.PageDown: SetVerticalOffset(VerticalOffset + (_surface?.ActualHeight ?? 0) * 0.9); break;
                default: return;
            }
            e.Handled = true;
        }
    }
}
