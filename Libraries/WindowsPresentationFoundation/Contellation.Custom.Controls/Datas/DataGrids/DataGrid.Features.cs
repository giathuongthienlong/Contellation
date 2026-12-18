using Contellation.Custom.Enums.Control.DataGrid;
using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Phần mở rộng của <see cref="DataGrid"/>: <b>phân trang</b> (client/server), <b>LoadMore</b> (cuộn vô hạn) và <b>nhóm dòng</b> (GroupBy).
    /// Hướng dẫn: <c>Datas/DataGrids/ReadMe.md</c>.
    /// </summary>
    public partial class DataGrid
    {
        #region Commands (pager)

        /// <summary>Lệnh về trang đầu.</summary>
        public static readonly RoutedCommand FirstPageCommand = new RoutedCommand(nameof(FirstPageCommand), typeof(DataGrid));

        /// <summary>Lệnh về trang trước.</summary>
        public static readonly RoutedCommand PreviousPageCommand = new RoutedCommand(nameof(PreviousPageCommand), typeof(DataGrid));

        /// <summary>Lệnh sang trang sau.</summary>
        public static readonly RoutedCommand NextPageCommand = new RoutedCommand(nameof(NextPageCommand), typeof(DataGrid));

        /// <summary>Lệnh tới trang cuối.</summary>
        public static readonly RoutedCommand LastPageCommand = new RoutedCommand(nameof(LastPageCommand), typeof(DataGrid));

        /// <summary>Lệnh mở rộng tất cả nhóm.</summary>
        public static readonly RoutedCommand ExpandAllGroupsCommand = new RoutedCommand(nameof(ExpandAllGroupsCommand), typeof(DataGrid));

        /// <summary>Lệnh thu gọn tất cả nhóm.</summary>
        public static readonly RoutedCommand CollapseAllGroupsCommand = new RoutedCommand(nameof(CollapseAllGroupsCommand), typeof(DataGrid));

        #endregion

        #region Fields

        private HashSet<object>? _pageItems;
        private bool _pagingBypass;
        private bool _pagingScheduled;
        private bool _pagingResetPending;
        private bool _isUpdatingPaging;
        private bool _loadMoreCheckScheduled;
        private GroupStyle? _autoGroupStyle;
        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        private System.Windows.Controls.ScrollViewer? _rowsScrollViewer;

        #endregion

        #region Paging properties

        /// <summary>
        /// Chế độ phân trang: <c>None</c> (mặc định), <c>Client</c> (DataGrid tự chia trang, giữ nguyên lọc/sắp xếp),
        /// <c>Server</c> (ứng dụng nạp từng trang qua <see cref="PageChanged"/> / <see cref="PageChangedCommand"/>).
        /// </summary>
        public DataGridPagingMode PagingMode
        {
            get => (DataGridPagingMode)GetValue(PagingModeProperty);
            set => SetValue(PagingModeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PagingMode"/>.</summary>
        public static readonly DependencyProperty PagingModeProperty = DependencyProperty.Register(nameof(PagingMode),
            typeof(DataGridPagingMode), typeof(DataGrid), new PropertyMetadata(DataGridPagingMode.None, (d, _) => ((DataGrid)d).InvalidatePaging(true)));

        /// <summary>Số dòng mỗi trang. Mặc định 20 (tối thiểu 1).</summary>
        public int PageSize
        {
            get => (int)GetValue(PageSizeProperty);
            set => SetValue(PageSizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PageSize"/>.</summary>
        public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(nameof(PageSize),
            typeof(int), typeof(DataGrid), new FrameworkPropertyMetadata(20, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPageSizeChanged, (_, value) => Math.Max(1, (int)value)));

        /// <summary>Trang hiện tại, đếm từ 1. Binding hai chiều.</summary>
        public int CurrentPage
        {
            get => (int)GetValue(CurrentPageProperty);
            set => SetValue(CurrentPageProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CurrentPage"/>.</summary>
        public static readonly DependencyProperty CurrentPageProperty = DependencyProperty.Register(nameof(CurrentPage),
            typeof(int), typeof(DataGrid), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnCurrentPageChanged, CoerceCurrentPage));

        /// <summary>
        /// Tổng số dòng. Phân trang Client: DataGrid tự tính (sau khi lọc). Phân trang Server: ứng dụng gán (binding).
        /// </summary>
        public int TotalItems
        {
            get => (int)GetValue(TotalItemsProperty);
            set => SetValue(TotalItemsProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="TotalItems"/>.</summary>
        public static readonly DependencyProperty TotalItemsProperty = DependencyProperty.Register(nameof(TotalItems),
            typeof(int), typeof(DataGrid), new PropertyMetadata(0, (d, _) => ((DataGrid)d).UpdatePageCounters()));

        /// <summary>Tổng số trang (ít nhất 1). Chỉ đọc.</summary>
        public int TotalPages
        {
            get => (int)GetValue(TotalPagesProperty);
            private set => SetValue(TotalPagesPropertyKey, value);
        }

        private static readonly DependencyPropertyKey TotalPagesPropertyKey = DependencyProperty.RegisterReadOnly(nameof(TotalPages),
            typeof(int), typeof(DataGrid), new PropertyMetadata(1));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="TotalPages"/>.</summary>
        public static readonly DependencyProperty TotalPagesProperty = TotalPagesPropertyKey.DependencyProperty;

        /// <summary>Các lựa chọn số dòng/trang trong thanh phân trang. Mặc định 10, 20, 50, 100.</summary>
        public IEnumerable PageSizes
        {
            get => (IEnumerable)GetValue(PageSizesProperty);
            set => SetValue(PageSizesProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PageSizes"/>.</summary>
        public static readonly DependencyProperty PageSizesProperty = DependencyProperty.Register(nameof(PageSizes),
            typeof(IEnumerable), typeof(DataGrid), new PropertyMetadata(new[] { 10, 20, 50, 100 }));

        /// <summary>
        /// Định dạng chữ thông tin trang: {0} = trang hiện tại, {1} = tổng số trang, {2} = tổng số dòng.
        /// Mặc định "Trang {0}/{1} · {2} dòng".
        /// </summary>
        public string PageInfoFormat
        {
            get => (string)GetValue(PageInfoFormatProperty);
            set => SetValue(PageInfoFormatProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PageInfoFormat"/>.</summary>
        public static readonly DependencyProperty PageInfoFormatProperty = DependencyProperty.Register(nameof(PageInfoFormat),
            typeof(string), typeof(DataGrid), new PropertyMetadata("Trang {0}/{1} · {2} dòng", (d, _) => ((DataGrid)d).UpdatePageInfoText()));

        /// <summary>Chữ thông tin trang đã định dạng theo <see cref="PageInfoFormat"/>. Chỉ đọc.</summary>
        public string PageInfoText
        {
            get => (string)GetValue(PageInfoTextProperty);
            private set => SetValue(PageInfoTextPropertyKey, value);
        }

        private static readonly DependencyPropertyKey PageInfoTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(PageInfoText),
            typeof(string), typeof(DataGrid), new PropertyMetadata(string.Empty));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="PageInfoText"/>.</summary>
        public static readonly DependencyProperty PageInfoTextProperty = PageInfoTextPropertyKey.DependencyProperty;

        /// <summary>Nhãn trước ô chọn số dòng/trang. Mặc định "Số dòng/trang:".</summary>
        public string PageSizeLabel
        {
            get => (string)GetValue(PageSizeLabelProperty);
            set => SetValue(PageSizeLabelProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PageSizeLabel"/>.</summary>
        public static readonly DependencyProperty PageSizeLabelProperty = DependencyProperty.Register(nameof(PageSizeLabel),
            typeof(string), typeof(DataGrid), new PropertyMetadata("Số dòng/trang:"));

        /// <summary>
        /// Lệnh chạy khi đổi trang hoặc đổi số dòng/trang (hữu ích cho phân trang Server).
        /// Tham số: <see cref="DataGridPageChangedEventArgs"/> (CurrentPage, PageSize, Skip).
        /// </summary>
        public ICommand? PageChangedCommand
        {
            get => (ICommand?)GetValue(PageChangedCommandProperty);
            set => SetValue(PageChangedCommandProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PageChangedCommand"/>.</summary>
        public static readonly DependencyProperty PageChangedCommandProperty = DependencyProperty.Register(nameof(PageChangedCommand),
            typeof(ICommand), typeof(DataGrid), new PropertyMetadata(null));

        /// <summary>Sự kiện khi đổi trang hoặc số dòng/trang.</summary>
        public event EventHandler<DataGridPageChangedEventArgs> PageChanged
        {
            add => AddHandler(PageChangedEvent, value);
            remove => RemoveHandler(PageChangedEvent, value);
        }

        /// <summary>Định danh sự kiện <see cref="PageChanged"/>.</summary>
        public static readonly RoutedEvent PageChangedEvent = EventManager.RegisterRoutedEvent(nameof(PageChanged),
            RoutingStrategy.Bubble, typeof(EventHandler<DataGridPageChangedEventArgs>), typeof(DataGrid));

        #endregion

        #region LoadMore properties

        /// <summary>
        /// Bật LoadMore (cuộn vô hạn): khi cuộn gần cuối, DataGrid đặt <see cref="IsLoadingMore"/> = <see langword="true"/>,
        /// phát <see cref="LoadMore"/> và chạy <see cref="LoadMoreCommand"/>. Mặc định <see langword="false"/>.
        /// Không nên dùng chung với phân trang.
        /// </summary>
        public bool IsLoadMoreEnabled
        {
            get => (bool)GetValue(IsLoadMoreEnabledProperty);
            set => SetValue(IsLoadMoreEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsLoadMoreEnabled"/>.</summary>
        public static readonly DependencyProperty IsLoadMoreEnabledProperty = DependencyProperty.Register(nameof(IsLoadMoreEnabled),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(false, (d, _) => ((DataGrid)d).ScheduleLoadMoreCheck()));

        /// <summary>Còn dữ liệu để tải. Đặt <see langword="false"/> khi đã hết. Mặc định <see langword="true"/>.</summary>
        public bool HasMoreItems
        {
            get => (bool)GetValue(HasMoreItemsProperty);
            set => SetValue(HasMoreItemsProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="HasMoreItems"/>.</summary>
        public static readonly DependencyProperty HasMoreItemsProperty = DependencyProperty.Register(nameof(HasMoreItems),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(true, (d, e) => { if (e.NewValue is true) { ((DataGrid)d).ScheduleLoadMoreCheck(); } }));

        /// <summary>
        /// Đang tải thêm (hiện dòng "Đang tải..." và chặn gọi lặp). Binding hai chiều: DataGrid đặt <see langword="true"/>,
        /// ứng dụng đặt lại <see langword="false"/> khi tải xong.
        /// </summary>
        public bool IsLoadingMore
        {
            get => (bool)GetValue(IsLoadingMoreProperty);
            set => SetValue(IsLoadingMoreProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsLoadingMore"/>.</summary>
        public static readonly DependencyProperty IsLoadingMoreProperty = DependencyProperty.Register(nameof(IsLoadingMore),
            typeof(bool), typeof(DataGrid), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, e) => { if (e.NewValue is false) { ((DataGrid)d).ScheduleLoadMoreCheck(); } }));

        /// <summary>Còn bao nhiêu dòng tới cuối thì bắt đầu tải thêm. Mặc định 5.</summary>
        public double LoadMoreThreshold
        {
            get => (double)GetValue(LoadMoreThresholdProperty);
            set => SetValue(LoadMoreThresholdProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreThreshold"/>.</summary>
        public static readonly DependencyProperty LoadMoreThresholdProperty = DependencyProperty.Register(nameof(LoadMoreThreshold),
            typeof(double), typeof(DataGrid), new PropertyMetadata(5d));

        /// <summary>Lệnh chạy khi cần tải thêm. Tham số: <see cref="LoadMoreCommandParameter"/>, nếu không có thì số dòng hiện có.</summary>
        public ICommand? LoadMoreCommand
        {
            get => (ICommand?)GetValue(LoadMoreCommandProperty);
            set => SetValue(LoadMoreCommandProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreCommand"/>.</summary>
        public static readonly DependencyProperty LoadMoreCommandProperty = DependencyProperty.Register(nameof(LoadMoreCommand),
            typeof(ICommand), typeof(DataGrid), new PropertyMetadata(null));

        /// <summary>Tham số truyền cho <see cref="LoadMoreCommand"/>.</summary>
        public object? LoadMoreCommandParameter
        {
            get => GetValue(LoadMoreCommandParameterProperty);
            set => SetValue(LoadMoreCommandParameterProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreCommandParameter"/>.</summary>
        public static readonly DependencyProperty LoadMoreCommandParameterProperty = DependencyProperty.Register(nameof(LoadMoreCommandParameter),
            typeof(object), typeof(DataGrid), new PropertyMetadata(null));

        /// <summary>Nội dung dòng đang tải. Mặc định "Đang tải...".</summary>
        public object? LoadingContent
        {
            get => GetValue(LoadingContentProperty);
            set => SetValue(LoadingContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadingContent"/>.</summary>
        public static readonly DependencyProperty LoadingContentProperty = DependencyProperty.Register(nameof(LoadingContent),
            typeof(object), typeof(DataGrid), new PropertyMetadata("Đang tải..."));

        /// <summary>Sự kiện khi cần tải thêm dữ liệu.</summary>
        public event RoutedEventHandler LoadMore
        {
            add => AddHandler(LoadMoreEvent, value);
            remove => RemoveHandler(LoadMoreEvent, value);
        }

        /// <summary>Định danh sự kiện <see cref="LoadMore"/>.</summary>
        public static readonly RoutedEvent LoadMoreEvent = EventManager.RegisterRoutedEvent(nameof(LoadMore),
            RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(DataGrid));

        #endregion

        #region Grouping properties

        /// <summary>
        /// Nhóm theo một hoặc nhiều thuộc tính, cách nhau dấu phẩy (ví dụ "Department" hoặc "Department, Team").
        /// Để trống để bỏ nhóm. Nếu chưa khai báo <see cref="ItemsControl.GroupStyle"/>, DataGrid tự dùng style nhóm mặc định
        /// (tiêu đề có nút mở/thu, tên nhóm và số dòng).
        /// </summary>
        public string? GroupBy
        {
            get => (string?)GetValue(GroupByProperty);
            set => SetValue(GroupByProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="GroupBy"/>.</summary>
        public static readonly DependencyProperty GroupByProperty = DependencyProperty.Register(nameof(GroupBy),
            typeof(string), typeof(DataGrid), new PropertyMetadata(null, (d, _) => ((DataGrid)d).ApplyGrouping()));

        /// <summary>Nhóm mở sẵn khi hiển thị. Mặc định <see langword="true"/>.</summary>
        public bool IsGroupExpanded
        {
            get => (bool)GetValue(IsGroupExpandedProperty);
            set => SetValue(IsGroupExpandedProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsGroupExpanded"/>.</summary>
        public static readonly DependencyProperty IsGroupExpandedProperty = DependencyProperty.Register(nameof(IsGroupExpanded),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(true));

        /// <summary>Hiện số dòng của nhóm trên tiêu đề nhóm. Mặc định <see langword="true"/>.</summary>
        public bool ShowGroupCount
        {
            get => (bool)GetValue(ShowGroupCountProperty);
            set => SetValue(ShowGroupCountProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowGroupCount"/>.</summary>
        public static readonly DependencyProperty ShowGroupCountProperty = DependencyProperty.Register(nameof(ShowGroupCount),
            typeof(bool), typeof(DataGrid), new PropertyMetadata(true));

        /// <summary>
        /// Template tiêu đề nhóm. DataContext là <see cref="CollectionViewGroup"/> (<c>Name</c>, <c>ItemCount</c>, <c>Items</c>).
        /// Mặc định hiện <c>Name</c>.
        /// </summary>
        public DataTemplate? GroupHeaderTemplate
        {
            get => (DataTemplate?)GetValue(GroupHeaderTemplateProperty);
            set => SetValue(GroupHeaderTemplateProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="GroupHeaderTemplate"/>.</summary>
        public static readonly DependencyProperty GroupHeaderTemplateProperty = DependencyProperty.Register(nameof(GroupHeaderTemplate),
            typeof(DataTemplate), typeof(DataGrid), new PropertyMetadata(null));

        #endregion

        #region Init (gọi từ constructor)

        private void InitializeFeatures()
        {
            CommandBindings.Add(new CommandBinding(FirstPageCommand, (_, _) => FirstPage(), (_, e) => e.CanExecute = PagingMode != DataGridPagingMode.None && CurrentPage > 1));
            CommandBindings.Add(new CommandBinding(PreviousPageCommand, (_, _) => PreviousPage(), (_, e) => e.CanExecute = PagingMode != DataGridPagingMode.None && CurrentPage > 1));
            CommandBindings.Add(new CommandBinding(NextPageCommand, (_, _) => NextPage(), (_, e) => e.CanExecute = PagingMode != DataGridPagingMode.None && CurrentPage < TotalPages));
            CommandBindings.Add(new CommandBinding(LastPageCommand, (_, _) => LastPage(), (_, e) => e.CanExecute = PagingMode != DataGridPagingMode.None && CurrentPage < TotalPages));
            CommandBindings.Add(new CommandBinding(ExpandAllGroupsCommand, (_, _) => ExpandAllGroups()));
            CommandBindings.Add(new CommandBinding(CollapseAllGroupsCommand, (_, _) => CollapseAllGroups()));

            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            AddHandler(System.Windows.Controls.ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnRowsScrollChanged));
            Loaded += (_, _) => ScheduleLoadMoreCheck();

            UpdatePageInfoText();
        }

        #endregion

        #region Paging

        /// <summary>Sang trang <paramref name="page"/> (đếm từ 1, tự giới hạn trong [1, <see cref="TotalPages"/>]).</summary>
        public void GoToPage(int page) => SetCurrentValue(CurrentPageProperty, page);

        /// <summary>Về trang đầu.</summary>
        public void FirstPage() => GoToPage(1);

        /// <summary>Về trang trước.</summary>
        public void PreviousPage() => GoToPage(CurrentPage - 1);

        /// <summary>Sang trang sau.</summary>
        public void NextPage() => GoToPage(CurrentPage + 1);

        /// <summary>Tới trang cuối.</summary>
        public void LastPage() => GoToPage(TotalPages);

        /// <summary>Tính lại trang (ví dụ sau khi ứng dụng thay đổi dữ liệu mà không qua INotifyCollectionChanged).</summary>
        public void RefreshPaging() => InvalidatePaging(false);

        private static object CoerceCurrentPage(DependencyObject d, object value)
        {
            var grid = (DataGrid)d;
            int page = (int)value;
            return Math.Max(1, Math.Min(page, Math.Max(1, grid.TotalPages)));
        }

        private static void OnCurrentPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var grid = (DataGrid)d;
            grid.UpdatePageInfoText();
            if (grid._isUpdatingPaging) { return; }

            grid.OnPageChanged();
        }

        private static void OnPageSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var grid = (DataGrid)d;
            grid.UpdatePageCounters();

            if (grid.CurrentPage != 1)
            {
                grid._isUpdatingPaging = true;
                try { grid.SetCurrentValue(CurrentPageProperty, 1); }
                finally { grid._isUpdatingPaging = false; }
            }

            grid.OnPageChanged();
        }

        private void OnPageChanged()
        {
            if (PagingMode == DataGridPagingMode.None) { return; }

            if (PagingMode == DataGridPagingMode.Client) { InvalidatePaging(false); }

            var args = new DataGridPageChangedEventArgs(PageChangedEvent, this, CurrentPage, PageSize);
            RaiseEvent(args);
            if (PageChangedCommand?.CanExecute(args) == true) { PageChangedCommand.Execute(args); }

            CommandManager.InvalidateRequerySuggested();
        }

        /// <summary>Lên lịch tính lại trang (gộp nhiều lần gọi trong cùng một lượt).</summary>
        /// <param name="resetToFirstPage">Về trang 1 (sau khi lọc).</param>
        internal void InvalidatePaging(bool resetToFirstPage)
        {
            _pagingResetPending |= resetToFirstPage;
            if (_pagingScheduled) { return; }

            _pagingScheduled = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdatePaging));
        }

        private void UpdatePaging()
        {
            _pagingScheduled = false;
            bool reset = _pagingResetPending;
            _pagingResetPending = false;

            ICollectionView? view = CollectionViewSource;

            if (PagingMode != DataGridPagingMode.Client)
            {
                if (_pageItems is not null)
                {
                    _pageItems = null;
                    SafeRefresh(view);
                }

                if (PagingMode == DataGridPagingMode.None) { SetCurrentValue(TotalItemsProperty, Items.Count); }
                UpdatePageCounters();
                if (reset && PagingMode == DataGridPagingMode.Server && CurrentPage != 1) { GoToPage(1); }
                return;
            }

            if (view is null) { return; }

            if (view is IEditableCollectionView editable && (editable.IsAddingNew || editable.IsEditingItem))
            {
                // Đang sửa dòng: thử lại sau.
                InvalidatePaging(reset);
                return;
            }

            // Lượt 1: lấy toàn bộ dòng sau lọc + sắp xếp (bỏ qua giới hạn trang).
            _pagingBypass = true;
            List<object> all;
            try
            {
                SafeRefresh(view);
                all = view.Cast<object>().Where(item => !CollectionView.NewItemPlaceholder.Equals(item)).ToList();
            }
            finally { _pagingBypass = false; }

            _isUpdatingPaging = true;
            try
            {
                SetCurrentValue(TotalItemsProperty, all.Count);
                UpdatePageCounters();
                if (reset) { SetCurrentValue(CurrentPageProperty, 1); }
                CoerceValue(CurrentPageProperty);
            }
            finally { _isUpdatingPaging = false; }

            int size = Math.Max(1, PageSize);
            _pageItems = new HashSet<object>(all.Skip((CurrentPage - 1) * size).Take(size), ReferenceEqualityComparer.Instance);

            // Lượt 2: chỉ hiện các dòng của trang hiện tại.
            SafeRefresh(view);
            UpdatePageInfoText();
            RenumberRows();
            CommandManager.InvalidateRequerySuggested();
        }

        private static void SafeRefresh(ICollectionView? view)
        {
            if (view is IEditableCollectionView editable && (editable.IsAddingNew || editable.IsEditingItem)) { return; }
            view?.Refresh();
        }

        private void UpdatePageCounters()
        {
            int pages = PagingMode == DataGridPagingMode.None ? 1 : Math.Max(1, (int)Math.Ceiling(TotalItems / (double)Math.Max(1, PageSize)));
            TotalPages = pages;

            if (!_isUpdatingPaging)
            {
                _isUpdatingPaging = PagingMode == DataGridPagingMode.Client;
                try { CoerceValue(CurrentPageProperty); }
                finally { _isUpdatingPaging = false; }
            }
            else
            {
                CoerceValue(CurrentPageProperty);
            }

            UpdatePageInfoText();
        }

        private void UpdatePageInfoText()
        {
            try { PageInfoText = string.Format(PageInfoFormat ?? string.Empty, CurrentPage, TotalPages, TotalItems); }
            catch (FormatException) { PageInfoText = PageInfoFormat ?? string.Empty; }
        }

        /// <summary>Dòng có nằm trong trang hiện tại không (dùng trong bộ lọc của view).</summary>
        private bool PassesPage(object item)
        {
            if (PagingMode != DataGridPagingMode.Client || _pagingBypass || _pageItems is null) { return true; }
            return _pageItems.Contains(item);
        }

        /// <summary>Số thứ tự bắt đầu của trang hiện tại (cho cột số dòng).</summary>
        private int RowNumberOffset => PagingMode == DataGridPagingMode.Client ? (CurrentPage - 1) * Math.Max(1, PageSize) : 0;

        private void RenumberRows()
        {
            if (!ShowRowsCount) { return; }

            int offset = RowNumberOffset;
            for (int i = 0; i < Items.Count; i++)
            {
                if (ItemContainerGenerator.ContainerFromIndex(i) is DataGridRow row) { row.Header = $"{offset + i + 1}"; }
            }
        }

        /// <summary>
        /// Các dòng đã qua bộ lọc cột (không giới hạn theo trang) — dùng để dựng danh sách giá trị trong popup lọc.
        /// </summary>
        private IEnumerable<object> FilteredSourceItems()
        {
            if (PagingMode != DataGridPagingMode.Client || CollectionViewSource?.SourceCollection is not IEnumerable source)
            {
                return Items.Cast<object>();
            }

            // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): criteria → _criteria (khai báo ở DataGrid.cs); chỉ đổi tên nội bộ.
            return source.Cast<object>().Where(item => _criteria.Values.All(predicate => predicate(item)));
        }

        #endregion

        #region LoadMore

        private void OnRowsScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            _rowsScrollViewer ??= GetTemplateChild("DG_ScrollViewer") as System.Windows.Controls.ScrollViewer;
            if (!ReferenceEquals(e.OriginalSource, _rowsScrollViewer)) { return; }
            if (e.VerticalChange == 0 && e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0) { return; }

            TryLoadMore();
        }

        private void ScheduleLoadMoreCheck()
        {
            if (!IsLoadMoreEnabled || _loadMoreCheckScheduled) { return; }

            _loadMoreCheckScheduled = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                _loadMoreCheckScheduled = false;
                TryLoadMore();
            }));
        }

        private void TryLoadMore()
        {
            if (!IsLoadMoreEnabled || !HasMoreItems || IsLoadingMore || !IsLoaded) { return; }

            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            _rowsScrollViewer ??= GetTemplateChild("DG_ScrollViewer") as System.Windows.Controls.ScrollViewer;
            if (_rowsScrollViewer is null) { return; }

            // Cuộn theo dòng (ảo hóa) thì đơn vị là dòng; cuộn theo pixel thì đổi ra px theo chiều cao dòng.
            double threshold = _rowsScrollViewer.CanContentScroll
                ? LoadMoreThreshold
                : LoadMoreThreshold * (double.IsNaN(RowHeight) ? Math.Max(MinRowHeight, 28) : RowHeight);

            if (!LoadMoreHelper.IsNearEnd(_rowsScrollViewer, threshold)) { return; }

            RequestLoadMore();
        }

        /// <summary>Yêu cầu tải thêm ngay. Không làm gì nếu LoadMore tắt, đang tải hoặc đã hết dữ liệu.</summary>
        public void RequestLoadMore()
        {
            if (!IsLoadMoreEnabled || !HasMoreItems || IsLoadingMore) { return; }

            SetCurrentValue(IsLoadingMoreProperty, true);
            RaiseEvent(new RoutedEventArgs(LoadMoreEvent, this));

            object? parameter = LoadMoreCommandParameter ?? Items.Count;
            if (LoadMoreCommand?.CanExecute(parameter) == true) { LoadMoreCommand.Execute(parameter); }
        }

        #endregion

        #region Grouping

        private void ApplyGrouping()
        {
            ICollectionView? view = CollectionViewSource;
            string[] properties = (GroupBy ?? string.Empty)
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToArray();

            if (view is not null && view.CanGroup)
            {
                using (view.DeferRefresh())
                {
                    view.GroupDescriptions.Clear();
                    foreach (string property in properties) { view.GroupDescriptions.Add(new PropertyGroupDescription(property)); }
                }
            }

            if (properties.Length > 0)
            {
                SetCurrentValue(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, true);

                if (GroupStyle.Count == 0 && TryFindResource("DefaultDataGridGroupItemStyle") is Style containerStyle)
                {
                    _autoGroupStyle = new GroupStyle { ContainerStyle = containerStyle };
                    GroupStyle.Add(_autoGroupStyle);
                }
            }
            else if (_autoGroupStyle is not null)
            {
                GroupStyle.Remove(_autoGroupStyle);
                _autoGroupStyle = null;
            }

            InvalidatePaging(false);
        }

        /// <summary>Mở rộng tất cả nhóm đang hiển thị (và nhóm tạo sau).</summary>
        public void ExpandAllGroups() => SetAllGroupsExpanded(true);

        /// <summary>Thu gọn tất cả nhóm đang hiển thị (và nhóm tạo sau).</summary>
        public void CollapseAllGroups() => SetAllGroupsExpanded(false);

        private void SetAllGroupsExpanded(bool expanded)
        {
            SetCurrentValue(IsGroupExpandedProperty, expanded);

            foreach (ToggleButton toggle in FindVisualChildren<ToggleButton>(this).Where(t => t.Name == "PART_GroupToggle"))
            {
                toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, expanded);
            }
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) { yield return match; }
                foreach (T nested in FindVisualChildren<T>(child)) { yield return nested; }
            }
        }

        #endregion

        #region Hooks từ DataGrid.cs

        /// <summary>Gọi khi ItemsSource đổi: áp lại nhóm, tính lại trang, kiểm tra LoadMore.</summary>
        private void OnItemsSourceChangedForFeatures()
        {
            _rowsScrollViewer = null;
            if (!string.IsNullOrWhiteSpace(GroupBy)) { ApplyGrouping(); }
            InvalidatePaging(true);
            ScheduleLoadMoreCheck();
        }

        /// <summary>Gọi sau khi bộ lọc cột thay đổi: về trang 1.</summary>
        private void OnColumnFilterChanged() => InvalidatePaging(true);

        #endregion
    }

    /// <summary>Dữ liệu của sự kiện <see cref="DataGrid.PageChanged"/> / tham số của <see cref="DataGrid.PageChangedCommand"/>.</summary>
    public class DataGridPageChangedEventArgs : RoutedEventArgs
    {
        /// <summary>Khởi tạo dữ liệu sự kiện đổi trang.</summary>
        public DataGridPageChangedEventArgs(RoutedEvent routedEvent, object source, int currentPage, int pageSize)
            : base(routedEvent, source)
        {
            CurrentPage = currentPage;
            PageSize = pageSize;
        }

        /// <summary>Trang hiện tại (đếm từ 1).</summary>
        public int CurrentPage { get; }

        /// <summary>Số dòng mỗi trang.</summary>
        public int PageSize { get; }

        /// <summary>Số dòng cần bỏ qua khi truy vấn (<c>(CurrentPage - 1) * PageSize</c>), tiện cho Skip/Take hoặc OFFSET.</summary>
        public int Skip => (CurrentPage - 1) * PageSize;
    }
}
