using System.Collections;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Thêm mới (mục 4): TabControl kéo-thả viết trong thư viện, kết hợp TabControls (style) và các tính năng chính của Dragablz (Dragablz nay đã gỡ khỏi thư viện)
    /// mà không cần thư viện ngoài:
    /// <list type="bullet">
    /// <item>Kéo để đổi thứ tự thẻ (<see cref="AllowDragReorder"/>).</item>
    /// <item>Kéo thẻ sang TabControl khác cùng <see cref="DragGroup"/> (kể cả ở cửa sổ khác trong ứng dụng).</item>
    /// <item>Kéo thẻ ra ngoài để tách thành cửa sổ mới (<see cref="AllowTearOut"/>, tuỳ biến bằng <see cref="TearOutWindowFactory"/>).</item>
    /// <item>Nút đóng thẻ (<see cref="ShowCloseButton"/>, <see cref="CloseTabCommand"/>, sự kiện <see cref="TabClosing"/>).</item>
    /// <item>Nút thêm thẻ (<see cref="ShowAddButton"/>, <see cref="NewItemFactory"/>, sự kiện <see cref="NewTabRequested"/>).</item>
    /// </list>
    /// Dùng như TabControl bình thường: thẻ khai báo trực tiếp (TabItem) hoặc ItemsSource. Với ItemsSource, nguồn phải là IList
    /// không cố định kích thước (ví dụ ObservableCollection) thì mới kéo/đóng/thêm được.
    /// </summary>
    [TemplatePart(Name = ElementHeaderStrip, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = ElementHeaderPanel, Type = typeof(Panel))]
    public class TabControl : System.Windows.Controls.TabControl
    {
        private const string ElementHeaderStrip = "PART_HeaderStrip";
        private const string ElementHeaderPanel = "PART_HeaderPanel";

        /// <summary>Đóng thẻ. Tham số: TabItem hoặc phần tử dữ liệu; không có tham số = thẻ đang chọn.</summary>
        public static readonly RoutedCommand CloseTabCommand = new(nameof(CloseTabCommand), typeof(TabControl));

        /// <summary>Thêm thẻ mới (giống nút +).</summary>
        public static readonly RoutedCommand AddTabCommand = new(nameof(AddTabCommand), typeof(TabControl));

        // Danh sách TabControl đang hiển thị (tham chiếu yếu) để tìm đích khi kéo thẻ sang control khác.
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): LoadedInstances → _loadedInstances. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly List<WeakReference<TabControl>> _loadedInstances = new();

        private FrameworkElement? _headerStrip;

        // Trạng thái kéo.
        private object? _pendingItem;
        private Point _pressPoint;
        private object? _dragItem;
        private bool _isDragging;
        private bool _releasingCapture;
        private Point _lastScreenPoint;
        private Popup? _ghost;

        static TabControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TabControl), new FrameworkPropertyMetadata(typeof(TabControl)));
            CommandManager.RegisterClassCommandBinding(typeof(TabControl), new CommandBinding(CloseTabCommand, OnCloseTabExecuted, OnCanCloseTab));
            CommandManager.RegisterClassCommandBinding(typeof(TabControl), new CommandBinding(AddTabCommand, OnAddTabExecuted, OnCanAddTab));
        }

        public TabControl()
        {
            Loaded += (_, _) => Register(this);
            Unloaded += (_, _) => { CancelDrag(); Unregister(this); };
        }

        #region Properties

        /// <summary>Cho phép kéo để đổi thứ tự thẻ (mặc định true).</summary>
        public bool AllowDragReorder
        {
            get => (bool)GetValue(AllowDragReorderProperty);
            set => SetValue(AllowDragReorderProperty, value);
        }
        public static readonly DependencyProperty AllowDragReorderProperty = DependencyProperty.Register(nameof(AllowDragReorder), typeof(bool),
            typeof(TabControl), new PropertyMetadata(true));

        /// <summary>
        /// Nhóm kéo-thả: thẻ chỉ được kéo sang TabControl có cùng giá trị (khác null). null (mặc định) = chỉ đổi thứ tự trong chính control.
        /// </summary>
        public string? DragGroup
        {
            get => (string?)GetValue(DragGroupProperty);
            set => SetValue(DragGroupProperty, value);
        }
        public static readonly DependencyProperty DragGroupProperty = DependencyProperty.Register(nameof(DragGroup), typeof(string),
            typeof(TabControl), new PropertyMetadata(null));

        /// <summary>Cho phép kéo thẻ ra ngoài để tách thành cửa sổ mới (mặc định false).</summary>
        public bool AllowTearOut
        {
            get => (bool)GetValue(AllowTearOutProperty);
            set => SetValue(AllowTearOutProperty, value);
        }
        public static readonly DependencyProperty AllowTearOutProperty = DependencyProperty.Register(nameof(AllowTearOut), typeof(bool),
            typeof(TabControl), new PropertyMetadata(false));

        /// <summary>Hiện nút đóng trên thẻ (mặc định false).</summary>
        public bool ShowCloseButton
        {
            get => (bool)GetValue(ShowCloseButtonProperty);
            set => SetValue(ShowCloseButtonProperty, value);
        }
        public static readonly DependencyProperty ShowCloseButtonProperty = DependencyProperty.Register(nameof(ShowCloseButton), typeof(bool),
            typeof(TabControl), new PropertyMetadata(false));

        /// <summary>Hiện nút + thêm thẻ (mặc định false).</summary>
        public bool ShowAddButton
        {
            get => (bool)GetValue(ShowAddButtonProperty);
            set => SetValue(ShowAddButtonProperty, value);
        }
        public static readonly DependencyProperty ShowAddButtonProperty = DependencyProperty.Register(nameof(ShowAddButton), typeof(bool),
            typeof(TabControl), new PropertyMetadata(false));

        /// <summary>Hàm tạo phần tử cho thẻ mới (nút +). null: thêm một TabItem trống (khi không dùng ItemsSource).</summary>
        public Func<object>? NewItemFactory
        {
            get => (Func<object>?)GetValue(NewItemFactoryProperty);
            set => SetValue(NewItemFactoryProperty, value);
        }
        public static readonly DependencyProperty NewItemFactoryProperty = DependencyProperty.Register(nameof(NewItemFactory), typeof(Func<object>),
            typeof(TabControl), new PropertyMetadata(null));

        /// <summary>
        /// Hàm tạo cửa sổ chứa TabControl mới khi tách thẻ. Nhận TabControl mới (đã có thẻ), trả về cửa sổ (chưa Show).
        /// null: tạo <see cref="Window"/> của thư viện với Title/Icon/kích thước theo cửa sổ nguồn.
        /// </summary>
        public Func<TabControl, System.Windows.Window>? TearOutWindowFactory
        {
            get => (Func<TabControl, System.Windows.Window>?)GetValue(TearOutWindowFactoryProperty);
            set => SetValue(TearOutWindowFactoryProperty, value);
        }
        public static readonly DependencyProperty TearOutWindowFactoryProperty = DependencyProperty.Register(nameof(TearOutWindowFactory),
            typeof(Func<TabControl, System.Windows.Window>), typeof(TabControl), new PropertyMetadata(null));

        /// <summary>
        /// Đóng cửa sổ chứa control khi không còn thẻ nào. Mặc định false; TabControl trong cửa sổ tách ra được đặt true.
        /// </summary>
        public bool CloseWindowWhenEmpty
        {
            get => (bool)GetValue(CloseWindowWhenEmptyProperty);
            set => SetValue(CloseWindowWhenEmptyProperty, value);
        }
        public static readonly DependencyProperty CloseWindowWhenEmptyProperty = DependencyProperty.Register(nameof(CloseWindowWhenEmpty), typeof(bool),
            typeof(TabControl), new PropertyMetadata(false));

        /// <summary>Nền vùng tiêu đề thẻ.</summary>
        public Brush? HeaderBackground
        {
            get => (Brush?)GetValue(HeaderBackgroundProperty);
            set => SetValue(HeaderBackgroundProperty, value);
        }
        public static readonly DependencyProperty HeaderBackgroundProperty = DependencyProperty.Register(nameof(HeaderBackground), typeof(Brush),
            typeof(TabControl), new PropertyMetadata(null));

        #endregion

        #region Events

        public static readonly RoutedEvent TabClosingEvent = EventManager.RegisterRoutedEvent(nameof(TabClosing), RoutingStrategy.Bubble,
            typeof(EventHandler<TabClosingEventArgs>), typeof(TabControl));
        /// <summary>Trước khi đóng thẻ (có thể huỷ).</summary>
        public event EventHandler<TabClosingEventArgs> TabClosing { add => AddHandler(TabClosingEvent, value); remove => RemoveHandler(TabClosingEvent, value); }

        public static readonly RoutedEvent TabClosedEvent = EventManager.RegisterRoutedEvent(nameof(TabClosed), RoutingStrategy.Bubble,
            typeof(EventHandler<TabClosingEventArgs>), typeof(TabControl));
        /// <summary>Sau khi thẻ đã bị gỡ.</summary>
        public event EventHandler<TabClosingEventArgs> TabClosed { add => AddHandler(TabClosedEvent, value); remove => RemoveHandler(TabClosedEvent, value); }

        public static readonly RoutedEvent NewTabRequestedEvent = EventManager.RegisterRoutedEvent(nameof(NewTabRequested), RoutingStrategy.Bubble,
            typeof(EventHandler<NewTabRequestedEventArgs>), typeof(TabControl));
        /// <summary>Khi nhấn nút + / AddTabCommand. Gán NewItem để thay phần tử mặc định.</summary>
        public event EventHandler<NewTabRequestedEventArgs> NewTabRequested { add => AddHandler(NewTabRequestedEvent, value); remove => RemoveHandler(NewTabRequestedEvent, value); }

        public static readonly RoutedEvent TabMovedEvent = EventManager.RegisterRoutedEvent(nameof(TabMoved), RoutingStrategy.Bubble,
            typeof(EventHandler<TabMovedEventArgs>), typeof(TabControl));
        /// <summary>Sau khi thẻ đổi vị trí hoặc chuyển sang TabControl khác (phát trên control đích).</summary>
        public event EventHandler<TabMovedEventArgs> TabMoved { add => AddHandler(TabMovedEvent, value); remove => RemoveHandler(TabMovedEvent, value); }

        public static readonly RoutedEvent TabTearingOutEvent = EventManager.RegisterRoutedEvent(nameof(TabTearingOut), RoutingStrategy.Bubble,
            typeof(EventHandler<TabTearOutEventArgs>), typeof(TabControl));
        /// <summary>Trước khi tách thẻ ra cửa sổ mới (có thể huỷ).</summary>
        public event EventHandler<TabTearOutEventArgs> TabTearingOut { add => AddHandler(TabTearingOutEvent, value); remove => RemoveHandler(TabTearingOutEvent, value); }

        public static readonly RoutedEvent TabTornOutEvent = EventManager.RegisterRoutedEvent(nameof(TabTornOut), RoutingStrategy.Bubble,
            typeof(EventHandler<TabTearOutEventArgs>), typeof(TabControl));
        /// <summary>Sau khi thẻ đã được tách ra cửa sổ mới.</summary>
        public event EventHandler<TabTearOutEventArgs> TabTornOut { add => AddHandler(TabTornOutEvent, value); remove => RemoveHandler(TabTornOutEvent, value); }

        #endregion

        #region Containers / template

        protected override DependencyObject GetContainerForItemOverride() => new TabItem();

        protected override bool IsItemItsOwnContainerOverride(object item) => item is System.Windows.Controls.TabItem;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _headerStrip = GetTemplateChild(ElementHeaderStrip) as FrameworkElement ?? GetTemplateChild(ElementHeaderPanel) as FrameworkElement;
        }

        #endregion

        #region Close / Add

        private static void OnCanCloseTab(object sender, CanExecuteRoutedEventArgs e)
        {
            var tc = (TabControl)sender;
            e.CanExecute = CanModify(tc) && tc.Items.Count > 0;
            e.Handled = true;
        }

        private static void OnCloseTabExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            var tc = (TabControl)sender;
            object? item = tc.ResolveItem(e.Parameter) ?? tc.SelectedItem;
            if (item != null) { tc.CloseTab(item); }
            e.Handled = true;
        }

        private static void OnCanAddTab(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = CanModify((TabControl)sender);
            e.Handled = true;
        }

        private static void OnAddTabExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            ((TabControl)sender).AddTab();
            e.Handled = true;
        }

        /// <summary>Đóng (gỡ) một thẻ: phát <see cref="TabClosing"/> (có thể huỷ) rồi <see cref="TabClosed"/>.</summary>
        public bool CloseTab(object item)
        {
            if (!CanModify(this) || Items.IndexOf(item) < 0) { return false; }

            var closing = new TabClosingEventArgs(TabClosingEvent, this, item);
            RaiseEvent(closing);
            if (closing.Cancel) { return false; }

            if (!TryRemove(this, item, out _)) { return false; }
            RaiseEvent(new TabClosingEventArgs(TabClosedEvent, this, item));
            CloseWindowIfEmpty();
            return true;
        }

        /// <summary>Thêm thẻ mới ở cuối (giống nút +) và chọn nó.</summary>
        public object? AddTab()
        {
            var args = new NewTabRequestedEventArgs(NewTabRequestedEvent, this, NewItemFactory?.Invoke());
            RaiseEvent(args);
            object? item = args.NewItem ?? (ItemsSource == null ? new TabItem { Header = "New tab" } : null);
            if (item == null || !CanAccept(this, item)) { return null; }

            Insert(this, item, Items.Count);
            SetCurrentValue(SelectedItemProperty, item);
            return item;
        }

        private object? ResolveItem(object? parameter)
        {
            if (parameter == null) { return null; }
            if (parameter is DependencyObject d && ItemContainerGenerator.ItemFromContainer(d) is var it && it != DependencyProperty.UnsetValue) { return it; }
            return Items.IndexOf(parameter) >= 0 ? parameter : null;
        }

        private void CloseWindowIfEmpty()
        {
            if (!CloseWindowWhenEmpty || Items.Count > 0) { return; }
            var window = System.Windows.Window.GetWindow(this);
            // Đóng sau khi sự kiện chuột hiện tại xử lý xong (tránh đóng cửa sổ giữa lúc đang xử lý input).
            if (window != null) { Dispatcher.BeginInvoke(new Action(window.Close)); }
        }

        #endregion

        #region Drag

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            _pendingItem = null;
            if (_isDragging || !(AllowDragReorder || AllowTearOut || DragGroup != null) || !CanModify(this)) { return; }

            var source = e.OriginalSource as DependencyObject;
            // Nhấn vào nút (đóng/thêm) trong tiêu đề thì không bắt đầu kéo.
            if (FindAncestor<ButtonBase>(source, this) != null) { return; }

            var container = FindAncestor<System.Windows.Controls.TabItem>(source, this);
            if (container == null || ItemsControlFromItemContainer(container) != this) { return; }
            if (container is TabItem ti && !ti.IsDraggable) { return; }

            var item = ItemContainerGenerator.ItemFromContainer(container);
            _pendingItem = item == DependencyProperty.UnsetValue ? container : item;
            _pressPoint = e.GetPosition(this);
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                _pendingItem = null;
                if (_isDragging) { EndDrag(commit: false); }
                return;
            }

            if (!_isDragging && _pendingItem != null)
            {
                Vector delta = e.GetPosition(this) - _pressPoint;
                if (Math.Abs(delta.X) >= SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(delta.Y) >= SystemParameters.MinimumVerticalDragDistance)
                {
                    BeginDrag(_pendingItem);
                    _pendingItem = null;
                }
            }

            if (_isDragging)
            {
                UpdateDrag(PointToScreen(e.GetPosition(this)));
                e.Handled = true;
            }
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            _pendingItem = null;
            if (_isDragging)
            {
                _lastScreenPoint = PointToScreen(e.GetPosition(this));
                EndDrag(commit: true);
                e.Handled = true;
            }
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (_isDragging && e.Key == Key.Escape)
            {
                EndDrag(commit: false);
                e.Handled = true;
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            // Mất capture ngoài ý muốn (Alt+Tab, cửa sổ khác chiếm chuột...) → huỷ kéo.
            if (_isDragging && !_releasingCapture) { EndDrag(commit: false); }
        }

        private void BeginDrag(object item)
        {
            _dragItem = item;
            _isDragging = true;
            SetCurrentValue(SelectedItemProperty, item);
            SetContainerDragging(item, true);
            Mouse.Capture(this, CaptureMode.SubTree);
        }

        /// <summary>Tiếp tục kéo trên control này sau khi thẻ vừa được chuyển sang từ control khác.</summary>
        private void ContinueDrag(object item, Point screenPoint)
        {
            UpdateLayout();
            _dragItem = item;
            _isDragging = true;
            _lastScreenPoint = screenPoint;
            SetContainerDragging(item, true);
            Mouse.Capture(this, CaptureMode.SubTree);
            System.Windows.Window.GetWindow(this)?.Activate();
        }

        private void UpdateDrag(Point screen)
        {
            if (_dragItem == null) { return; }
            _lastScreenPoint = screen;

            // 1) Trên dải tiêu đề của chính control → đổi thứ tự.
            if (IsOverHeader(this, screen))
            {
                HideGhost();
                if (AllowDragReorder) { ReorderTo(screen); }
                return;
            }

            // 2) Trên dải tiêu đề của TabControl khác cùng nhóm → chuyển thẻ sang đó và tiếp tục kéo ở đó.
            TabControl? target = FindTarget(screen);
            if (target != null)
            {
                TransferTo(target, screen);
                return;
            }

            // 3) Ra ngoài → hiện "bóng" thẻ theo chuột (nếu được phép tách ra cửa sổ mới).
            if (AllowTearOut) { ShowGhost(screen); }
        }

        private void EndDrag(bool commit)
        {
            object? item = _dragItem;
            Point screen = _lastScreenPoint;

            StopDragState();

            if (!commit || item == null) { return; }
            if (AllowTearOut && !IsOverHeader(this, screen, 24) && FindTarget(screen) == null)
            {
                TearOut(item, screen);
            }
        }

        private void CancelDrag()
        {
            if (_isDragging) { StopDragState(); }
            _pendingItem = null;
        }

        private void StopDragState()
        {
            if (_dragItem != null) { SetContainerDragging(_dragItem, false); }
            _dragItem = null;
            _isDragging = false;
            HideGhost();
            if (Mouse.Captured == this)
            {
                _releasingCapture = true;
                try { ReleaseMouseCapture(); }
                finally { _releasingCapture = false; }
            }
        }

        private void ReorderTo(Point screen)
        {
            if (_dragItem == null) { return; }
            int guard = Items.Count;
            while (guard-- > 0)
            {
                int current = Items.IndexOf(_dragItem);
                if (current < 0) { return; }

                bool horizontal = TabStripPlacement is Dock.Top or Dock.Bottom;
                int next = -1;
                if (current + 1 < Items.Count && TryGetScreenRect(current + 1, out Rect after) && IsPast(screen, after, horizontal, forward: true)) { next = current + 1; }
                else if (current > 0 && TryGetScreenRect(current - 1, out Rect before) && IsPast(screen, before, horizontal, forward: false)) { next = current - 1; }
                if (next < 0) { return; }

                if (!Move(this, current, next)) { return; }
                SetCurrentValue(SelectedItemProperty, _dragItem);
                UpdateLayout();
                SetContainerDragging(_dragItem, true);
                RaiseEvent(new TabMovedEventArgs(TabMovedEvent, this, _dragItem, this, current, this, next));
            }
        }

        private static bool IsPast(Point p, Rect r, bool horizontal, bool forward)
        {
            // Chỉ đổi chỗ khi chuột vượt qua tâm thẻ bên cạnh (trên cùng hàng) → không bị giật qua lại khi thẻ rộng hẹp khác nhau.
            if (horizontal)
            {
                if (p.Y < r.Top - 4 || p.Y > r.Bottom + 4) { return false; }
                double center = r.Left + r.Width / 2;
                return forward ? p.X > center : p.X < center;
            }
            double middle = r.Top + r.Height / 2;
            return forward ? p.Y > middle : p.Y < middle;
        }

        private void TransferTo(TabControl target, Point screen)
        {
            object item = _dragItem!;
            if (!CanAccept(target, item)) { return; }

            int oldIndex = Items.IndexOf(item);
            int newIndex = target.GetInsertIndex(screen);

            StopDragState();
            if (!TryRemove(this, item, out _)) { return; }
            Insert(target, item, newIndex);
            target.SetCurrentValue(SelectedItemProperty, item);

            target.RaiseEvent(new TabMovedEventArgs(TabMovedEvent, target, item, this, oldIndex, target, newIndex));
            target.ContinueDrag(item, screen);
            CloseWindowIfEmpty();
        }

        private void TearOut(object item, Point screen)
        {
            System.Windows.Window? ownWindow = System.Windows.Window.GetWindow(this);
            Point dip = ToDip(screen);

            // Thẻ cuối cùng trong cửa sổ đã tách ra → chỉ di chuyển cửa sổ (giống Dragablz), không tạo cửa sổ mới.
            if (Items.Count == 1 && CloseWindowWhenEmpty && ownWindow != null)
            {
                ownWindow.Left = dip.X - 40;
                ownWindow.Top = dip.Y - 10;
                return;
            }

            var tearing = new TabTearOutEventArgs(TabTearingOutEvent, this, item);
            RaiseEvent(tearing);
            if (tearing.Cancel) { return; }

            TabControl newTabControl = CreateTearOutTabControl();
            if (!CanAccept(newTabControl, item) || !TryRemove(this, item, out _)) { return; }
            Insert(newTabControl, item, 0);
            newTabControl.SetCurrentValue(SelectedItemProperty, item);

            System.Windows.Window window = TearOutWindowFactory?.Invoke(newTabControl) ?? CreateDefaultTearOutWindow(newTabControl, ownWindow);
            if (window.Content == null) { window.Content = newTabControl; }
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = dip.X - 40;
            window.Top = dip.Y - 10;
            window.Show();
            window.Activate();

            tearing = new TabTearOutEventArgs(TabTornOutEvent, this, item) { Window = window, NewTabControl = newTabControl };
            RaiseEvent(tearing);
            CloseWindowIfEmpty();
        }

        /// <summary>Tạo TabControl cho cửa sổ tách ra: sao chép cấu hình (style, template, nhóm kéo, nút...) của control nguồn.</summary>
        protected virtual TabControl CreateTearOutTabControl()
        {
            var tc = (TabControl)Activator.CreateInstance(GetType())!;
            tc.Style = Style;
            tc.DragGroup = DragGroup;
            tc.AllowDragReorder = AllowDragReorder;
            tc.AllowTearOut = AllowTearOut;
            tc.ShowCloseButton = ShowCloseButton;
            tc.ShowAddButton = ShowAddButton;
            tc.NewItemFactory = NewItemFactory;
            tc.TearOutWindowFactory = TearOutWindowFactory;
            tc.CloseWindowWhenEmpty = true;
            tc.TabStripPlacement = TabStripPlacement;
            tc.ItemTemplate = ItemTemplate;
            tc.ItemTemplateSelector = ItemTemplateSelector;
            tc.ItemContainerStyle = ItemContainerStyle;
            tc.ContentTemplate = ContentTemplate;
            tc.ContentTemplateSelector = ContentTemplateSelector;
            tc.DisplayMemberPath = DisplayMemberPath;
            tc.DataContext = DataContext;
            if (ReadLocalValue(HeaderBackgroundProperty) != DependencyProperty.UnsetValue) { tc.HeaderBackground = HeaderBackground; }

            // Nguồn dữ liệu cùng kiểu với nguồn gốc (để thẻ kéo qua lại giữa các cửa sổ được).
            if (ItemsSource is IList sourceList)
            {
                IList? list = null;
                try { list = Activator.CreateInstance(sourceList.GetType()) as IList; } catch { /* không có hàm tạo mặc định */ }
                tc.ItemsSource = list ?? new System.Collections.ObjectModel.ObservableCollection<object>();
            }
            return tc;
        }

        private System.Windows.Window CreateDefaultTearOutWindow(TabControl content, System.Windows.Window? source)
        {
            var window = new Window
            {
                Content = content,
                Title = source?.Title ?? string.Empty,
                Icon = source?.Icon,
                Width = Math.Max(320, ActualWidth),
                Height = Math.Max(240, ActualHeight + 48),
                ShowInTaskbar = true
            };
            return window;
        }

        private int GetInsertIndex(Point screen)
        {
            bool horizontal = TabStripPlacement is Dock.Top or Dock.Bottom;
            for (int i = 0; i < Items.Count; i++)
            {
                if (!TryGetScreenRect(i, out Rect r)) { continue; }
                if (horizontal)
                {
                    if (screen.Y > r.Bottom + 4 && i < Items.Count - 1) { continue; } // hàng dưới (TabPanel xuống dòng)
                    if (screen.X < r.Left + r.Width / 2) { return i; }
                }
                else if (screen.Y < r.Top + r.Height / 2) { return i; }
            }
            return Items.Count;
        }

        private bool TryGetScreenRect(int index, out Rect rect)
        {
            rect = Rect.Empty;
            if (ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement fe || !fe.IsVisible || PresentationSource.FromVisual(fe) == null) { return false; }
            rect = new Rect(fe.PointToScreen(new Point(0, 0)), fe.PointToScreen(new Point(fe.ActualWidth, fe.ActualHeight)));
            return true;
        }

        private static bool IsOverHeader(TabControl tc, Point screen, double tolerance = 8)
        {
            FrameworkElement? strip = tc._headerStrip;
            if (strip == null || !strip.IsVisible || PresentationSource.FromVisual(strip) == null) { return false; }
            var rect = new Rect(strip.PointToScreen(new Point(0, 0)), strip.PointToScreen(new Point(strip.ActualWidth, strip.ActualHeight)));
            rect.Inflate(tolerance, tolerance);
            return rect.Contains(screen);
        }

        private TabControl? FindTarget(Point screen)
        {
            if (string.IsNullOrEmpty(DragGroup) || _dragItem == null) { return null; }
            foreach (TabControl tc in AliveInstances())
            {
                if (ReferenceEquals(tc, this) || tc.DragGroup != DragGroup || !tc.IsVisible || !tc.IsEnabled) { continue; }
                if (IsOverHeader(tc, screen) && CanAccept(tc, _dragItem)) { return tc; }
            }
            return null;
        }

        private void SetContainerDragging(object item, bool value)
        {
            var container = item as TabItem ?? ItemContainerGenerator.ContainerFromItem(item) as TabItem;
            container?.SetIsDragging(value);
        }

        private void ShowGhost(Point screen)
        {
            if (_dragItem == null) { return; }
            if (_ghost == null)
            {
                var container = _dragItem as System.Windows.Controls.TabItem ?? ItemContainerGenerator.ContainerFromItem(_dragItem) as System.Windows.Controls.TabItem;
                var presenter = new ContentPresenter
                {
                    Content = container?.Header ?? _dragItem,
                    ContentTemplate = container?.HeaderTemplate ?? ItemTemplate,
                    Margin = new Thickness(10, 6, 10, 6)
                };
                var border = new Border { Child = presenter, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Opacity = 0.9 };
                // Đổi (pt56u - bảng màu chuẩn): khoá cũ PopupBackground/AccentBrush/ControlForeground → khoá chuẩn C_* qua ColorKeys (tránh gõ sai chuỗi; khoá cũ vẫn còn làm alias).
                border.SetResourceReference(Border.BackgroundProperty, Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.PopupBackground));
                border.SetResourceReference(Border.BorderBrushProperty, Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.Accent));
                border.SetResourceReference(TextElement.ForegroundProperty, Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.TextPrimary));
                _ghost = new Popup
                {
                    Child = border,
                    AllowsTransparency = true,
                    Placement = PlacementMode.Absolute,
                    IsHitTestVisible = false,
                    Focusable = false
                };
            }
            Point dip = ToDip(screen);
            _ghost.HorizontalOffset = dip.X + 12;
            _ghost.VerticalOffset = dip.Y + 8;
            _ghost.IsOpen = true;
        }

        private void HideGhost()
        {
            if (_ghost == null) { return; }
            _ghost.IsOpen = false;
            _ghost = null;
        }

        private Point ToDip(Point screen)
        {
            var source = PresentationSource.FromVisual(this);
            return source?.CompositionTarget != null ? source.CompositionTarget.TransformFromDevice.Transform(screen) : screen;
        }

        #endregion

        #region Collection helpers

        private static void Register(TabControl tc)
        {
            lock (_loadedInstances)
            {
                _loadedInstances.RemoveAll(w => !w.TryGetTarget(out var t) || ReferenceEquals(t, tc));
                _loadedInstances.Add(new WeakReference<TabControl>(tc));
            }
        }

        private static void Unregister(TabControl tc)
        {
            lock (_loadedInstances) { _loadedInstances.RemoveAll(w => !w.TryGetTarget(out var t) || ReferenceEquals(t, tc)); }
        }

        private static List<TabControl> AliveInstances()
        {
            lock (_loadedInstances)
            {
                var list = new List<TabControl>();
                foreach (var w in _loadedInstances) { if (w.TryGetTarget(out var t)) { list.Add(t); } }
                return list;
            }
        }

        /// <summary>Có thể thêm/xoá/đổi chỗ thẻ không (Items trực tiếp, hoặc ItemsSource là IList không cố định).</summary>
        private static bool CanModify(TabControl tc) =>
            tc.ItemsSource == null || (tc.ItemsSource is IList list && !list.IsFixedSize && !list.IsReadOnly);

        private static bool CanAccept(TabControl tc, object item)
        {
            if (!CanModify(tc)) { return false; }
            if (tc.ItemsSource is not IList list) { return true; }
            // IList<T> kiểu cụ thể: chỉ nhận phần tử đúng kiểu T.
            Type? elementType = list.GetType().GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IList<>))?.GetGenericArguments()[0];
            return elementType == null || elementType.IsInstanceOfType(item);
        }

        private static bool TryRemove(TabControl tc, object item, out int index)
        {
            index = tc.Items.IndexOf(item);
            if (index < 0) { return false; }
            if (tc.ItemsSource is IList list)
            {
                if (list.IsFixedSize || list.IsReadOnly) { return false; }
                list.Remove(item);
                return true;
            }
            if (tc.ItemsSource != null) { return false; }
            tc.Items.Remove(item);
            return true;
        }

        private static void Insert(TabControl tc, object item, int index)
        {
            if (tc.ItemsSource is IList list)
            {
                list.Insert(Math.Max(0, Math.Min(index, list.Count)), item);
                return;
            }
            tc.Items.Insert(Math.Max(0, Math.Min(index, tc.Items.Count)), item);
        }

        private static bool Move(TabControl tc, int from, int to)
        {
            object item = tc.Items[from];
            if (tc.ItemsSource is IList list)
            {
                if (list.IsFixedSize || list.IsReadOnly) { return false; }
                int src = list.IndexOf(item);
                int dst = list.IndexOf(tc.Items[to]);
                if (src < 0 || dst < 0) { return false; }
                // ObservableCollection<T>.Move giữ nguyên container (mượt hơn Remove + Insert).
                MethodInfo? move = list.GetType().GetMethod("Move", new[] { typeof(int), typeof(int) });
                if (move != null) { move.Invoke(list, new object[] { src, dst }); }
                else { list.RemoveAt(src); list.Insert(dst, item); }
                return true;
            }
            if (tc.ItemsSource != null) { return false; }
            tc.Items.RemoveAt(from);
            tc.Items.Insert(to, item);
            return true;
        }

        private static T? FindAncestor<T>(DependencyObject? d, DependencyObject stopAt) where T : DependencyObject
        {
            while (d != null && !ReferenceEquals(d, stopAt))
            {
                if (d is T t) { return t; }
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return null;
        }

        #endregion
    }
}
