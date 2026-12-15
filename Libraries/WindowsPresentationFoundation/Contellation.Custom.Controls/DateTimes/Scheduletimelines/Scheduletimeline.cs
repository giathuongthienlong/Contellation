using Contellation.Custom.Controls.DateTimes.Scheduletimelines;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = ElementGridTimeline, Type = typeof(Grid))]
    [TemplatePart(Name = ElementGridMainGrid, Type = typeof(Grid))]
    [TemplatePart(Name = ElementScrollViewerMainData, Type = typeof(ScrollViewer))]
    [TemplatePart(Name = ElementStackPanelThreads, Type = typeof(StackPanel))]
    [TemplatePart(Name = ElementStackPanelMainData, Type = typeof(StackPanel))]
    [TemplatePart(Name = ElementPopupInfo, Type = typeof(Popup))]
    [TemplatePart(Name = ElementCcInfo, Type = typeof(ContentControl))]
    [TemplatePart(Name = ElementTimeBar, Type = typeof(TimeBar))]
    // Sửa: thêm INotifyPropertyChanged — lớp đã có event PropertyChanged và template dùng DataTrigger trên IsNeedSidePanel/IsOnManipulate,
    // nhưng WPF chỉ lắng nghe PropertyChanged khi lớp khai báo interface này → trigger không bao giờ cập nhật.
    public class Scheduletimeline : Control, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // Thêm DefaultStyleKey: thiếu → không lấy được style/template trong Scheduletimeline.xaml khi chỉ merge theme.
        static Scheduletimeline()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Scheduletimeline), new FrameworkPropertyMetadata(typeof(Scheduletimeline)));
        }

        // ===================================================================================================
        // Mục 5: kết hợp TimeBar vào Scheduletimeline.
        // TimeBar (PART_TimeBar, nằm dưới vùng dữ liệu) là thanh điều hướng thời gian của lịch:
        //  - SelectedTime luôn là thời điểm GIỮA vùng nhìn. Kéo/nhấn trên TimeBar → lịch cuộn tới thời điểm đó (giữ nguyên độ rộng vùng nhìn);
        //    kéo/zoom lịch → TimeBar chạy theo.
        //  - Hotspots của TimeBar = khoảng [Begin, End] của mọi Job trong Data → thấy ngay chỗ nào có việc.
        //  - ShowTimeBar=False ẩn TimeBar (giữ hành vi cũ). TimeBar vẫn dùng độc lập được như trước.
        // ===================================================================================================
        private TimeBar? timeBar_Navigator;
        private const string ElementTimeBar = "PART_TimeBar";
        private bool _syncingSelectedTime;
        private int _hotspotsSignature;
        private Line? SelectedMarker;

        /// <summary>Hiện TimeBar điều hướng dưới lịch (mặc định <see langword="true"/>).</summary>
        public bool ShowTimeBar
        {
            get { return (bool)GetValue(ShowTimeBarProperty); }
            set { SetValue(ShowTimeBarProperty, value); }
        }
        public static readonly DependencyProperty ShowTimeBarProperty = DependencyProperty.Register(nameof(ShowTimeBar), typeof(bool),
            typeof(Scheduletimeline), new PropertyMetadata(true, (d, _) => ((Scheduletimeline)d).RedrawNowMarker()));

        /// <summary>
        /// Thời điểm đang chọn = giữa vùng nhìn (LeftEdge..RightEdge). Gán giá trị → lịch cuộn để thời điểm này nằm giữa.
        /// Mặc định binding hai chiều.
        /// </summary>
        public DateTime SelectedTime
        {
            get { return (DateTime)GetValue(SelectedTimeProperty); }
            set { SetValue(SelectedTimeProperty, value); }
        }
        public static readonly DependencyProperty SelectedTimeProperty = DependencyProperty.Register(nameof(SelectedTime), typeof(DateTime),
            typeof(Scheduletimeline), new FrameworkPropertyMetadata(default(DateTime), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedTimeChanged));

        private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var timeline = (Scheduletimeline)d;
            var oldValue = (DateTime)e.OldValue;
            var newValue = (DateTime)e.NewValue;

            if (!timeline._syncingSelectedTime && newValue != default)
            {
                // Đưa thời điểm được chọn về giữa vùng nhìn, giữ nguyên độ rộng.
                var half = TimeSpan.FromTicks((timeline.RightEdge - timeline.LeftEdge).Ticks / 2);
                timeline._syncingSelectedTime = true;
                try
                {
                    timeline.LeftEdge = newValue - half;
                    timeline.RightEdge = newValue + half;
                }
                finally { timeline._syncingSelectedTime = false; }
                timeline.RedrawGrid();
            }

            timeline.RaiseEvent(new RoutedPropertyChangedEventArgs<DateTime>(oldValue, newValue, SelectedTimeChangedEvent));
        }

        /// <summary>Phát khi <see cref="SelectedTime"/> đổi (kéo TimeBar, kéo/zoom lịch hoặc gán từ code).</summary>
        public static readonly RoutedEvent SelectedTimeChangedEvent = EventManager.RegisterRoutedEvent(nameof(SelectedTimeChanged), RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<DateTime>), typeof(Scheduletimeline));

        public event RoutedPropertyChangedEventHandler<DateTime> SelectedTimeChanged
        {
            add => AddHandler(SelectedTimeChangedEvent, value);
            remove => RemoveHandler(SelectedTimeChangedEvent, value);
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

        /// <summary>Đổ Hotspots của TimeBar theo các Job (chỉ khi dữ liệu thay đổi, so bằng chữ ký đơn giản).</summary>
        private void UpdateTimeBarHotspots()
        {
            if (timeBar_Navigator == null) return;
            var jobs = Data?.Items?.Where(i => i?.Jobs != null).SelectMany(i => i.Jobs).Where(j => j != null && j.End > j.Begin).ToList()
                       ?? new List<TimelinerJob>();
            int signature = jobs.Count;
            foreach (var j in jobs) { signature = unchecked(signature * 31 + j.Begin.GetHashCode() * 17 + j.End.GetHashCode()); }
            if (signature == _hotspotsSignature && timeBar_Navigator.Hotspots.Count == jobs.Count) return;
            _hotspotsSignature = signature;

            timeBar_Navigator.Hotspots.Clear();
            foreach (var j in jobs) { timeBar_Navigator.Hotspots.Add(new Contellation.Custom.Structs.DateTimeRange(j.Begin, j.End)); }
        }

        /// <summary>Phần tử nguồn sự kiện chuột có nằm trong TimeBar không (để lịch không chiếm chuột khi người dùng thao tác trên TimeBar).</summary>
        private bool IsFromTimeBar(object? source)
        {
            if (timeBar_Navigator == null || source is not DependencyObject d) return false;
            while (d != null)
            {
                if (ReferenceEquals(d, timeBar_Navigator)) return true;
                if (ReferenceEquals(d, this)) return false;
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        /// <summary>Bút vẽ đường kẻ theo chủ đề (SeparatorBrush), thay cho SystemColors.ActiveBorderBrush cố định.</summary>
        private Brush LineBrush => TryFindResource("SeparatorBrush") as Brush ?? SystemColors.ActiveBorderBrush;

        private Grid? grid_Timeline;
        private const string ElementGridTimeline = nameof(grid_Timeline)/*"grid_Timeline"*/;

        private Grid? grid_MainGrid;
        private const string ElementGridMainGrid = nameof(grid_MainGrid)/*"grid_MainGrid"*/;

        private ScrollViewer? scrollViewer_MainData;
        private const string ElementScrollViewerMainData = nameof(scrollViewer_MainData)/*"scrollViewer_MainData"*/;

        private StackPanel? stackPanel_Threads;
        private const string ElementStackPanelThreads = nameof(stackPanel_Threads)/*"stackPanel_Threads"*/;

        private StackPanel? stackPanel_MainData;
        private const string ElementStackPanelMainData = nameof(stackPanel_MainData)/*"stackPanel_MainData"*/;

        private Popup? popup_info;
        private const string ElementPopupInfo = nameof(popup_info)/*"popup_info"*/;

        private ContentControl? cc_info;
        private const string ElementCcInfo = nameof(cc_info)/*"cc_info"*/;

        private Point initMousePoint;
        private DateTime initCaptureLeftEdge;
        private DateTime initCaptureRightEdge;
        private TimeSpan initCaptureScalePx;
        private Line NowMarker1;
        private Line NowMarker2;
        private CultureInfo cultureInfo = CultureInfo.GetCultureInfo("en");

        public bool IsOnManipulate { get; private set; }
        public bool IsNeedSidePanel => Data?.IsNeedSidePanel ?? true;

        public TimelinerData Data
        {
            get { return (TimelinerData)GetValue(DataProperty); }
            set { SetValue(DataProperty, value); }
        }
        public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(TimelinerData),
                typeof(Scheduletimeline), new PropertyMetadata(null, new PropertyChangedCallback(DataPropertyChangedCallback)));
        private static void DataPropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Scheduletimeline)
            {
                Scheduletimeline input = (Scheduletimeline)d;
                if (e.NewValue != null && e.NewValue is TimelinerData)
                {
                    input.PropertyChanged?.Invoke(input, new PropertyChangedEventArgs(nameof(IsNeedSidePanel)));
                }
                input.RedrawGrid();
            }
        }

        public DateTime Now
        {
            get { return (DateTime)GetValue(NowProperty); }
            set { SetValue(NowProperty, value); }
        }
        public static readonly DependencyProperty NowProperty = DependencyProperty.Register(nameof(Now), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now, new PropertyChangedCallback(NowPropertyChangedCallback)));
        private static void NowPropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Scheduletimeline)
            {
                Scheduletimeline input = (Scheduletimeline)d;
                if (e.NewValue != null && e.NewValue is DateTime)
                {
                    if (input.TrackNow && e.OldValue != null && e.OldValue != default && e.NewValue != default)
                    {
                        input.LeftEdge += (DateTime)e.NewValue - (DateTime)e.OldValue;
                        input.RightEdge += (DateTime)e.NewValue - (DateTime)e.OldValue;
                        input.RedrawGrid();
                    }
                }
                input.RedrawNowMarker();
            }
        }

        public DateTime LeftEdge
        {
            get { return (DateTime)GetValue(LeftEdgeProperty); }
            set { SetValue(LeftEdgeProperty, value); }
        }
        public static readonly DependencyProperty LeftEdgeProperty = DependencyProperty.Register(nameof(LeftEdge), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now - TimeSpan.FromMinutes(10), new PropertyChangedCallback(EdgePropertyChangedCallback)));

        public DateTime RightEdge
        {
            get { return (DateTime)GetValue(RightEdgeProperty); }
            set { SetValue(RightEdgeProperty, value); }
        }
        public static readonly DependencyProperty RightEdgeProperty = DependencyProperty.Register(nameof(RightEdge), typeof(DateTime),
                typeof(Scheduletimeline), new PropertyMetadata(DateTime.Now + TimeSpan.FromMinutes(10), new PropertyChangedCallback(EdgePropertyChangedCallback)));
        private static void EdgePropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Scheduletimeline)
            {
                Scheduletimeline input = (Scheduletimeline)d;
                if (e.NewValue != null && e.NewValue is DateTime)
                {

                }
                input.RedrawGrid();
                // Mục 5: đổi LeftEdge/RightEdge từ code/binding → SelectedTime (giữa vùng nhìn) và TimeBar cập nhật theo.
                input.SyncSelectedTimeFromView();
            }
        }

        public bool TrackNow
        {
            get { return (bool)GetValue(TrackNowProperty); }
            set { SetValue(TrackNowProperty, value); }
        }
        public static readonly DependencyProperty TrackNowProperty = DependencyProperty.Register(nameof(TrackNow), typeof(bool),
            typeof(Scheduletimeline), new PropertyMetadata(false));

        public DataTemplate DataTemplatePopup
        {
            get { return (DataTemplate)GetValue(DataTemplatePopupProperty); }
            set { SetValue(DataTemplatePopupProperty, value); }
        }
        public static readonly DependencyProperty DataTemplatePopupProperty = DependencyProperty.Register(nameof(DataTemplatePopup),
            typeof(DataTemplate), typeof(Scheduletimeline), new PropertyMetadata(null));

        public Scheduletimeline()
        {
            Loaded += OnLoaded;

            // Sửa: giá trị mặc định LeftEdge/RightEdge/Now trong PropertyMetadata được tính MỘT lần lúc nạp kiểu (DateTime.Now tĩnh)
            // → control tạo sau đó vài giờ vẫn hiển thị khung giờ cũ. Gán lại theo thời điểm tạo control (SetCurrentValue: không đè binding/giá trị người dùng).
            var now = DateTime.Now;
            SetCurrentValue(NowProperty, now);
            SetCurrentValue(LeftEdgeProperty, now - TimeSpan.FromMinutes(10));
            SetCurrentValue(RightEdgeProperty, now + TimeSpan.FromMinutes(10));

            // Thêm: trước đây đổi kích thước control không vẽ lại thước thời gian/dữ liệu.
            SizeChanged += (_, _) => RedrawGrid();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            grid_Timeline = GetTemplateChild(ElementGridTimeline) is Grid Timeline ? Timeline : new Grid();
            grid_MainGrid = GetTemplateChild(ElementGridMainGrid) is Grid MainGrid ? MainGrid : new Grid();
            scrollViewer_MainData = GetTemplateChild(ElementScrollViewerMainData) is ScrollViewer MainData ? MainData : new ScrollViewer();
            stackPanel_Threads = GetTemplateChild(ElementStackPanelThreads) is StackPanel Threads ? Threads : new StackPanel();
            stackPanel_MainData = GetTemplateChild(ElementStackPanelMainData) is StackPanel _MainData ? _MainData : new StackPanel();
            popup_info = GetTemplateChild(ElementPopupInfo) is Popup popupinfo ? popupinfo : new Popup();
            cc_info = GetTemplateChild(ElementCcInfo) is ContentControl ccinfo ? ccinfo : new ContentControl();

            // Mục 5: TimeBar điều hướng (tùy chọn trong template). SelectedTime đồng bộ qua binding hai chiều trong template.
            timeBar_Navigator = GetTemplateChild(ElementTimeBar) as TimeBar;
            _hotspotsSignature = 0;
            UpdateTimeBarHotspots();
        }

        protected override void OnPreviewMouseUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseUp(e);
            // Sửa: chỉ xử lý khi đang kéo lịch. Trước đây mọi lần nhả chuột trái đều bị đánh dấu Handled ở pha Preview
            // → phần tử con (nút trong popup, TimeBar...) không nhận được MouseUp.
            if (e.LeftButton == MouseButtonState.Released && IsOnManipulate)
            {
                IsOnManipulate = false;
                //popup_info.IsOpen = false;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOnManipulate)));
                Mouse.Capture(null);
                e.Handled = true;
            }
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (IsOnManipulate && e.LeftButton == MouseButtonState.Pressed && !popup_info.IsOpen)
            {
                double deltapx = initMousePoint.X - e.GetPosition(this as IInputElement).X;
                //double deltapx = initMousePoint.X - e.GetPosition(this).X;
                LeftEdge = initCaptureLeftEdge + TimeSpan.FromMilliseconds(deltapx * initCaptureScalePx.TotalMilliseconds);
                RightEdge = initCaptureRightEdge + TimeSpan.FromMilliseconds(deltapx * initCaptureScalePx.TotalMilliseconds);
                RedrawGrid();
                // Mục 5: TimeBar chạy theo khi kéo lịch.
                SyncSelectedTimeFromView();
                e.Handled = true;
            }
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            // Sửa: chưa có template → grid_Timeline null (NullReferenceException). Lăn chuột trên TimeBar → để TimeBar đổi khoảng vạch, không zoom lịch.
            if (grid_Timeline == null || IsFromTimeBar(e.OriginalSource)) { base.OnPreviewMouseWheel(e); return; }
            if (e.LeftButton == MouseButtonState.Pressed)
            {

            }
            else
            {
                var speed = Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl) ? 0.2 : 0.05;
                var xSize = grid_Timeline.ActualWidth;
                var posx = e.GetPosition(this as IInputElement).X;
                //var posx = e.GetPosition(this).X;
                var weight = 0.5;
                if (posx >= 0 && posx < xSize)
                {
                    weight = posx / xSize;
                }

                var span = RightEdge - LeftEdge;
                if (e.Delta < 0)
                {
                    LeftEdge -= TimeSpan.FromMilliseconds(span.TotalMilliseconds * speed * weight);
                    RightEdge += TimeSpan.FromMilliseconds(span.TotalMilliseconds * speed * (1 - weight));
                }
                else
                {
                    LeftEdge += TimeSpan.FromMilliseconds(span.TotalMilliseconds * speed * weight);
                    RightEdge -= TimeSpan.FromMilliseconds(span.TotalMilliseconds * speed * (1 - weight));
                }
            }
            RedrawGrid();
            // Mục 5: zoom quanh chuột làm giữa vùng nhìn thay đổi → cập nhật SelectedTime/TimeBar.
            SyncSelectedTimeFromView();
            base.OnPreviewMouseWheel(e);
            //e.Handled = true;
        }

        protected virtual void OnLoaded(object sender, RoutedEventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
            RedrawGrid();
            // Mục 5: SelectedTime chưa được gán (mặc định) → lấy giữa vùng nhìn để TimeBar hiển thị đúng chỗ.
            if (SelectedTime == default) { SyncSelectedTimeFromView(); }
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            // Mục 5: thao tác trên TimeBar do TimeBar tự xử lý (trước đó lịch chụp chuột ở pha Preview nên TimeBar không kéo được).
            if (IsFromTimeBar(e.OriginalSource) && !(popup_info?.IsOpen ?? false)) { base.OnPreviewMouseDown(e); return; }

            if (e.LeftButton == MouseButtonState.Pressed && Mouse.Capture(this as IInputElement) && !popup_info.IsOpen)
            {
                initMousePoint = e.GetPosition(this as IInputElement);
                //initMousePoint = e.GetPosition(this);
                initCaptureLeftEdge = LeftEdge;
                initCaptureRightEdge = RightEdge;
                initCaptureScalePx = TimeSpan.FromMilliseconds((RightEdge - LeftEdge).TotalMilliseconds / grid_Timeline.ActualWidth);
                IsOnManipulate = true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOnManipulate)));
                //e.Handled = true;

            }
            if (popup_info.IsOpen)
            {
                Mouse.Capture(null);
                popup_info.IsOpen = false;
                IsOnManipulate = false;
                e.Handled = true;
            }
            else base.OnPreviewMouseDown(e);
        }

        public void RedrawNowMarker()
        {
            if (grid_Timeline == null || grid_MainGrid == null) return;
            var xSize = grid_Timeline.ActualWidth;
            var span = RightEdge - LeftEdge;
            var nowOffset = (Now - LeftEdge).ToPixcel(span, xSize);
            if (grid_Timeline.Children.Contains(NowMarker1))
            {
                NowMarker1.X1 = nowOffset;
                NowMarker1.X2 = nowOffset;
            }
            else
            {
                NowMarker1 = new Line
                {
                    X1 = nowOffset,
                    X2 = nowOffset,
                    Y1 = 0,
                    Y2 = grid_Timeline.ActualHeight,
                    // Đổi màu đỏ cố định sang DangerBrush của chủ đề.
                    Stroke = TryFindResource("DangerBrush") as Brush ?? Brushes.Red,
                    StrokeThickness = 1,
                };
                grid_Timeline.Children.Add(NowMarker1);
            }
            if (grid_MainGrid.Children.Contains(NowMarker2))
            {
                NowMarker2.X1 = nowOffset;
                NowMarker2.X2 = nowOffset;
            }
            else
            {
                NowMarker2 = new Line
                {
                    X1 = nowOffset,
                    X2 = nowOffset,
                    Y1 = 0,
                    Y2 = grid_MainGrid.ActualHeight,
                    Stroke = TryFindResource("DangerBrush") as Brush ?? Brushes.Red,
                    StrokeThickness = 1,
                };
                grid_MainGrid.Children.Add(NowMarker2);
            }

            // Mục 5: vạch thời điểm đang chọn (giữa vùng nhìn, đồng bộ với TimeBar) trên vùng dữ liệu.
            var selectedOffset = (SelectedTime - LeftEdge).ToPixcel(span, xSize);
            bool showSelected = ShowTimeBar && SelectedTime != default;
            if (SelectedMarker == null || !grid_MainGrid.Children.Contains(SelectedMarker))
            {
                SelectedMarker = new Line { Y1 = 0, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 2 }, IsHitTestVisible = false };
                SelectedMarker.SetResourceReference(Shape.StrokeProperty, "AccentBrush");
                grid_MainGrid.Children.Add(SelectedMarker);
            }
            SelectedMarker.X1 = selectedOffset;
            SelectedMarker.X2 = selectedOffset;
            SelectedMarker.Y2 = grid_MainGrid.ActualHeight;
            SelectedMarker.Visibility = showSelected ? Visibility.Visible : Visibility.Collapsed;
        }

        public void RedrawGrid()
        {
            if (grid_Timeline == null || !IsLoaded) return;
            var xSize = grid_Timeline.ActualWidth;
            grid_Timeline.Children.Clear();
            grid_MainGrid.Children.Clear();

            TextBlock test = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Text = "yyyy.MM.dd HH:MM:SS",
                FontSize = FontSize
            };
            test.Measure(new Size(500, 100));
            double widthTextMajor = test.DesiredSize.Width + 8;
            var span = RightEdge - LeftEdge;
            var majorModeWidthNormal = span.NearSpanMode().ModeToSpan(LeftEdge).ToPixcel(span, xSize);
            var majorModeWidthLess = (span.NearSpanMode() - 1).ModeToSpan(LeftEdge).ToPixcel(span, xSize);

            var majorMode = majorModeWidthLess >= widthTextMajor ? span.NearSpanMode() - 1 : majorModeWidthNormal >= widthTextMajor ? span.NearSpanMode() : span.NearSpanMode() + 1;
            var minorMode = majorMode - 1;

            var leftEdgeMajor = LeftEdge.GetMajorLeftEdge(majorMode);
            var currentMajor = leftEdgeMajor;

            while (currentMajor <= RightEdge)
            {
                var majorSpan = majorMode.ModeToSpan(currentMajor);
                var majorWithPx = majorSpan.ToPixcel(span, xSize);
                var majorOffset = currentMajor - leftEdgeMajor - (LeftEdge - leftEdgeMajor);
                var majorOffsetPx = majorOffset.ToPixcel(span, xSize);

                var border = new Border
                {
                    Width = majorWithPx,
                    Margin = new Thickness(majorOffsetPx, 0, 0, 0),
                    BorderBrush = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                    BorderThickness = new Thickness(1, 0, 1, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock
                            {
                                Text = currentMajor.ToFullString(majorMode),
                                HorizontalAlignment = (majorOffsetPx < 0 && !(majorOffsetPx + majorWithPx > xSize))
                                    ? HorizontalAlignment.Right : (majorOffsetPx + majorWithPx > xSize && !(majorOffsetPx < 0))
                                    ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                                Margin = new Thickness(majorOffsetPx < 0 && majorOffsetPx + majorWithPx > xSize ? (LeftEdge - currentMajor).ToPixcel(span, xSize) : 2, 2, majorOffsetPx < 0 && majorOffsetPx + majorWithPx > xSize ? (currentMajor + majorSpan - RightEdge).ToPixcel(span, xSize) : 2, 2)
                            },
                            new Grid
                            {
                                ClipToBounds = true,
                            }
                        }
                    }
                };

                test = new TextBlock
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Text = "77",
                    FontSize = FontSize
                };
                test.Measure(new Size(100, 100));
                double widthTextMinor = test.DesiredSize.Width + 10;

                var currentMinor = currentMajor;
                var minorSpan = minorMode.ModeToSpan(currentMinor);
                var minorWithPx = minorSpan.ToPixcel(span, xSize);
                var reduceFactor = minorWithPx > 0 && widthTextMinor / minorWithPx > 1 ? (Math.Round(widthTextMinor / minorWithPx / 2, MidpointRounding.AwayFromZero) * 2) : 1;
                minorSpan = TimeSpan.FromMilliseconds(minorSpan.TotalMilliseconds * reduceFactor);
                while (currentMinor < currentMajor + majorSpan - minorSpan)
                {
                    currentMinor += minorSpan;
                    minorSpan = minorMode.ModeToSpan(currentMinor);
                    minorWithPx = minorSpan.ToPixcel(span, xSize);
                    reduceFactor = minorWithPx > 0 && widthTextMinor / minorWithPx > 1 ? (Math.Round(widthTextMinor / minorWithPx / 2, MidpointRounding.AwayFromZero) * 2) : 1;
                    minorSpan = TimeSpan.FromMilliseconds(minorSpan.TotalMilliseconds * reduceFactor);
                    minorWithPx *= reduceFactor;
                    var minorOffset = currentMinor - currentMajor;
                    var minorOffsetPx = minorOffset.ToPixcel(span, xSize);
                    ((border.Child as StackPanel).Children[1] as Grid).Children.Add(new TextBlock
                    {
                        Text = currentMinor.ToLastString(minorMode),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        TextAlignment = System.Windows.TextAlignment.Center,
                        Width = minorWithPx,
                        Margin = new Thickness(minorOffsetPx - minorWithPx / 2, 0, 2, 0)
                    });
                    grid_MainGrid.Children.Add(new Line
                    {
                        X1 = majorOffsetPx + minorOffsetPx,
                        X2 = majorOffsetPx + minorOffsetPx,
                        Y1 = 0,
                        Y2 = grid_MainGrid.ActualHeight,
                        Stroke = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                        StrokeThickness = 1,
                    });
                }

                grid_Timeline.Children.Add(border);
                grid_MainGrid.Children.Add(new Line
                {
                    X1 = majorOffsetPx,
                    X2 = majorOffsetPx,
                    Y1 = 0,
                    Y2 = grid_MainGrid.ActualHeight,
                    Stroke = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                    StrokeThickness = 1,
                });
                currentMajor += majorSpan;
            }
            RedrawNowMarker();
            RedrawData();
        }

        public void RedrawData()
        {
            if (grid_Timeline == null) return;
            // Mục 5: đồng bộ Hotspots của TimeBar theo dữ liệu (bỏ qua nếu không đổi).
            UpdateTimeBarHotspots();
            var xSize = grid_Timeline.ActualWidth;
            stackPanel_Threads.Children.Clear();
            stackPanel_MainData.Children.Clear();
            if (Data == null || Data.Items == null || !(Data.Items?.Count() > 0)) return;

            var span = RightEdge - LeftEdge;

            TextBlock test = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Text = "Test",
                FontSize = FontSize
            };
            test.Measure(new Size(100, 100));
            double heightText = test.DesiredSize.Height;

            foreach (var item in Data.Items)
            {
                var isTextUp = (item.Jobs?.Any(x => !string.IsNullOrEmpty(x.TextUp)) ?? false);
                var isTextDown = (item.Jobs?.Any(x => !string.IsNullOrEmpty(x.TextDown)) ?? false);
                var heightItem = heightText + 4 + (isTextUp ? heightText + 2 : 0);
                stackPanel_Threads.Children.Add(new Border
                {
                    BorderBrush = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = new TextBlock
                    {
                        Text = item.Name,
                        Margin = new Thickness(2),
                        // Sửa: chữ trắng cố định trên nền sáng (ControlBrush) → không đọc được. Dùng Foreground của control.
                        Foreground = Foreground,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        TextAlignment = System.Windows.TextAlignment.Right,
                        //FlowDirection = FlowDirection.RightToLeft,
                    },
                    Height = heightItem,
                    ToolTip = item.Description
                });
                var bd = new Border
                {
                    BorderBrush = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = new Grid(),
                    Height = heightItem,
                };
                double lastItemLeftEdge = double.NaN;
                // Sửa: Jobs = null → NullReferenceException.
                foreach (var job in (item.Jobs ?? new List<TimelinerJob>()).OrderByDescending(x => x.Begin))
                {
                    if (job.End > LeftEdge && job.Begin < RightEdge)
                    {
                        double width = (job.End - job.Begin).ToPixcel(span, xSize);
                        var gr = new Grid
                        {
                            Margin = new Thickness((job.Begin - LeftEdge).ToPixcel(span, xSize), 0, 0, 0),
                            Background = Brushes.Transparent,
                            HorizontalAlignment = HorizontalAlignment.Left,
                        };
                        gr.PreviewMouseDown += (s, e) =>
                        {
                            // Sửa: khoá "defaultTemplate" không tồn tại trong Resources của control → popup trống.
                            // Mặc định lấy template "ScheduletimelineJobPopupTemplate" khai báo trong Scheduletimeline.xaml; chữ theo chủ đề (bỏ màu đen cố định).
                            cc_info.ContentTemplate = DataTemplatePopup ?? TryFindResource("ScheduletimelineJobPopupTemplate") as DataTemplate;
                            cc_info.Content = job;
                            popup_info.IsOpen = true;
                            Mouse.Capture(this);
                            e.Handled = true;
                        };

                        if (width > 6)
                        {
                            var br = new Border
                            {
                                Width = (job.End - job.Begin).ToPixcel(span, xSize),
                                Margin = new Thickness(0, isTextUp ? heightText : 0, 0, isTextDown ? heightText : 0),
                                CornerRadius = new CornerRadius(4),
                                Background = !job.IsStripedColor ? job.Color.Clone()
                                    : new LinearGradientBrush
                                    {
                                        MappingMode = BrushMappingMode.Absolute,
                                        EndPoint = new Point(8, 8),
                                        SpreadMethod = GradientSpreadMethod.Repeat,
                                        GradientStops =
                                        {
                                            new GradientStop
                                            {
                                                Offset = 0,
                                                Color = (job.Color as SolidColorBrush)?.Color ?? Colors.Gray /* Sửa: ép kiểu (SolidColorBrush) ném InvalidCastException với brush khác */
                                            },
                                            new GradientStop
                                            {
                                                Offset = 0.5,
                                                Color = (job.Color as SolidColorBrush)?.Color ?? Colors.Gray /* Sửa: ép kiểu (SolidColorBrush) ném InvalidCastException với brush khác */
                                            },
                                            new GradientStop
                                            {
                                                Offset = 0.5,
                                                Color = Colors.LightGray
                                            },
                                            new GradientStop
                                            {
                                                Offset = 1,
                                                Color = Colors.LightGray
                                            }
                                        }
                                    },
                                BorderBrush = LineBrush, /* đổi màu đường kẻ cố định sang SeparatorBrush theo chủ đề */
                                BorderThickness = new Thickness(1),
                                HorizontalAlignment = HorizontalAlignment.Left,
                                VerticalAlignment = VerticalAlignment.Center,
                                Child = new TextBlock
                                {
                                    Text = job.Name,
                                    Margin = new Thickness(1)
                                }
                            };
                            if (!string.IsNullOrEmpty(job.TextUp))
                            {
                                test = new TextBlock
                                {
                                    HorizontalAlignment = HorizontalAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Bottom,
                                    Text = job.TextUp,
                                    FontSize = FontSize
                                };
                                test.Measure(new Size(100, 100));
                                var oversize = (job.Begin - LeftEdge).ToPixcel(span, xSize) + test.DesiredSize.Width + 8 > lastItemLeftEdge;

                                if (!oversize)
                                {
                                    var textUp = new TextBlock
                                    {
                                        Text = job.TextUp,
                                        Margin = new Thickness(0, 0, 0, heightText + (isTextDown ? heightText : 0))
                                    };
                                    gr.Children.Add(textUp);
                                }
                            }

                            if (gr.Margin.Left < 0)
                            {
                                br.Width = br.Width + gr.Margin.Left;
                                gr.Margin = new Thickness(0);
                                (br.Child as TextBlock).Text = "<-" + (br.Child as TextBlock).Text;
                            }
                            if (gr.Margin.Left + br.Width > xSize)
                            {
                                //br.Width = br.Margin.Left - br.Width;
                                (br.Child as TextBlock).Text = (br.Child as TextBlock).Text + "->";
                            }
                            lastItemLeftEdge = (job.Begin - LeftEdge).ToPixcel(span, xSize);
                            gr.Children.Add(br);
                        }
                        else
                        {
                            var height = heightItem - 4;
                            var ln = new Path
                            {
                                Data = Geometry.Parse(string.Format(cultureInfo, "M 0 {0} L3 {1} L6 {0} L3 {1} L3 3 L6 0 L3 3 L0 0 L3 3 L3 {1} Z", height, height - 3)),
                                Width = 6,
                                Height = height,
                                Stroke = job.Color.Clone(),
                                StrokeThickness = 2,
                                HorizontalAlignment = HorizontalAlignment.Left,
                                VerticalAlignment = VerticalAlignment.Center,
                            };
                            gr.Children.Add(ln);

                            test = new TextBlock
                            {
                                HorizontalAlignment = HorizontalAlignment.Center,
                                VerticalAlignment = VerticalAlignment.Bottom,
                                Text = job.Name,
                                FontSize = FontSize
                            };
                            test.Measure(new Size(100, 100));

                            var oversize = (job.Begin - LeftEdge).ToPixcel(span, xSize) + test.DesiredSize.Width + 8 > lastItemLeftEdge;
                            if (!oversize)
                            {
                                var tx = new TextBlock
                                {
                                    Text = job.Name,
                                    Margin = new Thickness(6, isTextUp ? heightText : 0, 0, isTextDown ? heightText : 0)
                                };
                                gr.Children.Add(tx);
                            }
                            lastItemLeftEdge = (job.Begin - LeftEdge).ToPixcel(span, xSize);
                        }
                        (bd.Child as Grid).Children.Add(gr);
                    }
                }

                stackPanel_MainData.Children.Add(bd);
            }
        }
    }
}
