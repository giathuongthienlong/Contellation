using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// ComboBox của Contellation: giao diện thống nhất với TextBox (<c>ui:Element.Icon</c>, <c>ui:Element.Placeholder</c>),
    /// nút xóa lựa chọn, ô tìm kiếm trong danh sách xổ xuống và tính năng <b>LoadMore</b> (tải thêm khi cuộn gần cuối).
    /// </summary>
    /// <remarks>
    /// Dùng tiền tố <c>ui:</c> để không nhầm với <see cref="System.Windows.Controls.ComboBox"/>.
    /// Hướng dẫn chi tiết: <c>Boxes/Combo/ReadMe.md</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// &lt;ui:ComboBox ItemsSource="{Binding Customers}" DisplayMemberPath="Name"
    ///              SelectedItem="{Binding SelectedCustomer}"
    ///              IsSearchEnabled="True" ClearButtonEnabled="True"
    ///              IsLoadMoreEnabled="True" HasMoreItems="{Binding HasMore}"
    ///              IsLoadingMore="{Binding IsLoading}" LoadMoreCommand="{Binding LoadMoreCommand}" /&gt;
    /// </code>
    /// </example>
    // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
    [TemplatePart(Name = PartDropDownScrollViewer, Type = typeof(System.Windows.Controls.ScrollViewer))]
    [TemplatePart(Name = PartDropDownBorder, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartSearchTextBox, Type = typeof(System.Windows.Controls.TextBox))]
    [TemplatePart(Name = PartClearButton, Type = typeof(ButtonBase))]
    public class ComboBox : System.Windows.Controls.ComboBox
    {
        /// <summary>Tên phần ScrollViewer của danh sách xổ xuống trong template.</summary>
        protected const string PartDropDownScrollViewer = "PART_DropDownScrollViewer";

        /// <summary>Tên phần khung của danh sách xổ xuống (nhận sự kiện cuộn cho LoadMore).</summary>
        protected const string PartDropDownBorder = "PART_DropDownBorder";

        /// <summary>Tên phần ô tìm kiếm trong danh sách xổ xuống.</summary>
        protected const string PartSearchTextBox = "PART_SearchTextBox";

        /// <summary>Tên phần nút xóa lựa chọn.</summary>
        protected const string PartClearButton = "PART_ClearButton";

        private FrameworkElement? _dropDownBorder;
        private System.Windows.Controls.TextBox? _searchTextBox;
        private ButtonBase? _clearButton;
        private bool _isFilterAttached;

        /// <summary>Dùng style mặc định riêng của <see cref="ComboBox"/> (Themes/Generic.xaml).</summary>
        static ComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ComboBox), new FrameworkPropertyMetadata(typeof(ComboBox)));
        }

        #region Clear button

        /// <summary>Hiện nút (x) để xóa lựa chọn hiện tại. Mặc định <see langword="false"/>.</summary>
        public bool ClearButtonEnabled
        {
            get => (bool)GetValue(ClearButtonEnabledProperty);
            set => SetValue(ClearButtonEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ClearButtonEnabled"/>.</summary>
        public static readonly DependencyProperty ClearButtonEnabledProperty = DependencyProperty.Register(nameof(ClearButtonEnabled),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(false));

        /// <summary>Có lựa chọn để xóa hay không (dùng cho nút xóa trong template). Chỉ đọc.</summary>
        public bool HasSelection
        {
            get => (bool)GetValue(HasSelectionProperty);
            protected set => SetValue(HasSelectionPropertyKey, value);
        }

        private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasSelection),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(false));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="HasSelection"/>.</summary>
        public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

        #endregion

        #region Search

        /// <summary>Hiện ô tìm kiếm ở đầu danh sách xổ xuống. Mặc định <see langword="false"/>.</summary>
        public bool IsSearchEnabled
        {
            get => (bool)GetValue(IsSearchEnabledProperty);
            set => SetValue(IsSearchEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsSearchEnabled"/>.</summary>
        public static readonly DependencyProperty IsSearchEnabledProperty = DependencyProperty.Register(nameof(IsSearchEnabled),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(false, OnSearchSettingsChanged));

        /// <summary>
        /// Chữ đang tìm (binding hai chiều). Khi <see cref="IsClientFilterEnabled"/> = <see langword="false"/>,
        /// ứng dụng tự lọc/tải lại dữ liệu theo giá trị này (nên dùng <c>Delay</c> trong binding).
        /// </summary>
        public string? SearchText
        {
            get => (string?)GetValue(SearchTextProperty);
            set => SetValue(SearchTextProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SearchText"/>.</summary>
        public static readonly DependencyProperty SearchTextProperty = DependencyProperty.Register(nameof(SearchText),
            typeof(string), typeof(ComboBox), new FrameworkPropertyMetadata(string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSearchSettingsChanged));

        /// <summary>
        /// Thuộc tính dùng để so khớp khi tìm (ví dụ "Name" hoặc "Customer.Name").
        /// Mặc định dùng <see cref="ItemsControl.DisplayMemberPath"/>, nếu trống thì <see cref="object.ToString"/>.
        /// </summary>
        public string? SearchMemberPath
        {
            get => (string?)GetValue(SearchMemberPathProperty);
            set => SetValue(SearchMemberPathProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SearchMemberPath"/>.</summary>
        public static readonly DependencyProperty SearchMemberPathProperty = DependencyProperty.Register(nameof(SearchMemberPath),
            typeof(string), typeof(ComboBox), new PropertyMetadata(null, OnSearchSettingsChanged));

        /// <summary>
        /// <see langword="true"/> (mặc định): control tự lọc danh sách theo <see cref="SearchText"/> (không phân biệt hoa thường và dấu tiếng Việt).
        /// <see langword="false"/>: không lọc, ứng dụng tự xử lý (tìm phía server).
        /// </summary>
        public bool IsClientFilterEnabled
        {
            get => (bool)GetValue(IsClientFilterEnabledProperty);
            set => SetValue(IsClientFilterEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsClientFilterEnabled"/>.</summary>
        public static readonly DependencyProperty IsClientFilterEnabledProperty = DependencyProperty.Register(nameof(IsClientFilterEnabled),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(true, OnSearchSettingsChanged));

        /// <summary>Chữ gợi ý trong ô tìm kiếm. Mặc định "Tìm kiếm...".</summary>
        public string? SearchPlaceholder
        {
            get => (string?)GetValue(SearchPlaceholderProperty);
            set => SetValue(SearchPlaceholderProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SearchPlaceholder"/>.</summary>
        public static readonly DependencyProperty SearchPlaceholderProperty = DependencyProperty.Register(nameof(SearchPlaceholder),
            typeof(string), typeof(ComboBox), new PropertyMetadata("Tìm kiếm..."));

        /// <summary>Xóa chữ tìm kiếm khi đóng danh sách. Mặc định <see langword="true"/>.</summary>
        public bool ClearSearchOnClose
        {
            get => (bool)GetValue(ClearSearchOnCloseProperty);
            set => SetValue(ClearSearchOnCloseProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ClearSearchOnClose"/>.</summary>
        public static readonly DependencyProperty ClearSearchOnCloseProperty = DependencyProperty.Register(nameof(ClearSearchOnClose),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(true));

        /// <summary>Nội dung hiện khi danh sách trống (và không đang tải). Mặc định "Không có dữ liệu".</summary>
        public object? EmptyContent
        {
            get => GetValue(EmptyContentProperty);
            set => SetValue(EmptyContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="EmptyContent"/>.</summary>
        public static readonly DependencyProperty EmptyContentProperty = DependencyProperty.Register(nameof(EmptyContent),
            typeof(object), typeof(ComboBox), new PropertyMetadata("Không có dữ liệu"));

        #endregion

        #region LoadMore

        /// <summary>
        /// Bật LoadMore: khi danh sách xổ xuống cuộn gần cuối (hoặc chưa đủ dài để cuộn), control đặt
        /// <see cref="IsLoadingMore"/> = <see langword="true"/>, phát sự kiện <see cref="LoadMore"/> và chạy <see cref="LoadMoreCommand"/>.
        /// Mặc định <see langword="false"/>.
        /// </summary>
        public bool IsLoadMoreEnabled
        {
            get => (bool)GetValue(IsLoadMoreEnabledProperty);
            set => SetValue(IsLoadMoreEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsLoadMoreEnabled"/>.</summary>
        public static readonly DependencyProperty IsLoadMoreEnabledProperty = DependencyProperty.Register(nameof(IsLoadMoreEnabled),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(false));

        /// <summary>
        /// Còn dữ liệu để tải hay không. Đặt <see langword="false"/> khi đã tải hết để ngừng gọi LoadMore. Mặc định <see langword="true"/>.
        /// </summary>
        public bool HasMoreItems
        {
            get => (bool)GetValue(HasMoreItemsProperty);
            set => SetValue(HasMoreItemsProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="HasMoreItems"/>.</summary>
        public static readonly DependencyProperty HasMoreItemsProperty = DependencyProperty.Register(nameof(HasMoreItems),
            typeof(bool), typeof(ComboBox), new PropertyMetadata(true, OnLoadMoreStateChanged));

        /// <summary>
        /// Đang tải thêm (hiện dòng "Đang tải..." ở cuối danh sách và chặn gọi lặp). Binding hai chiều:
        /// control đặt <see langword="true"/> khi phát LoadMore, ứng dụng đặt lại <see langword="false"/> khi tải xong.
        /// </summary>
        public bool IsLoadingMore
        {
            get => (bool)GetValue(IsLoadingMoreProperty);
            set => SetValue(IsLoadingMoreProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsLoadingMore"/>.</summary>
        public static readonly DependencyProperty IsLoadingMoreProperty = DependencyProperty.Register(nameof(IsLoadingMore),
            typeof(bool), typeof(ComboBox), new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLoadMoreStateChanged));

        /// <summary>Khoảng cách (px) tới cuối danh sách thì bắt đầu tải thêm. Mặc định 48.</summary>
        public double LoadMoreThreshold
        {
            get => (double)GetValue(LoadMoreThresholdProperty);
            set => SetValue(LoadMoreThresholdProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreThreshold"/>.</summary>
        public static readonly DependencyProperty LoadMoreThresholdProperty = DependencyProperty.Register(nameof(LoadMoreThreshold),
            typeof(double), typeof(ComboBox), new PropertyMetadata(48d));

        /// <summary>Lệnh chạy khi cần tải thêm. Tham số: <see cref="LoadMoreCommandParameter"/>, nếu không có thì <see cref="SearchText"/>.</summary>
        public ICommand? LoadMoreCommand
        {
            get => (ICommand?)GetValue(LoadMoreCommandProperty);
            set => SetValue(LoadMoreCommandProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreCommand"/>.</summary>
        public static readonly DependencyProperty LoadMoreCommandProperty = DependencyProperty.Register(nameof(LoadMoreCommand),
            typeof(ICommand), typeof(ComboBox), new PropertyMetadata(null));

        /// <summary>Tham số truyền cho <see cref="LoadMoreCommand"/>.</summary>
        public object? LoadMoreCommandParameter
        {
            get => GetValue(LoadMoreCommandParameterProperty);
            set => SetValue(LoadMoreCommandParameterProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadMoreCommandParameter"/>.</summary>
        public static readonly DependencyProperty LoadMoreCommandParameterProperty = DependencyProperty.Register(nameof(LoadMoreCommandParameter),
            typeof(object), typeof(ComboBox), new PropertyMetadata(null));

        /// <summary>Nội dung dòng đang tải ở cuối danh sách. Mặc định "Đang tải...".</summary>
        public object? LoadingContent
        {
            get => GetValue(LoadingContentProperty);
            set => SetValue(LoadingContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LoadingContent"/>.</summary>
        public static readonly DependencyProperty LoadingContentProperty = DependencyProperty.Register(nameof(LoadingContent),
            typeof(object), typeof(ComboBox), new PropertyMetadata("Đang tải..."));

        /// <summary>Sự kiện phát khi cần tải thêm dữ liệu.</summary>
        public event RoutedEventHandler LoadMore
        {
            add => AddHandler(LoadMoreEvent, value);
            remove => RemoveHandler(LoadMoreEvent, value);
        }

        /// <summary>Định danh sự kiện <see cref="LoadMore"/>.</summary>
        public static readonly RoutedEvent LoadMoreEvent = EventManager.RegisterRoutedEvent(nameof(LoadMore),
            RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ComboBox));

        #endregion

        #region Template & overrides

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            if (_dropDownBorder is not null) { _dropDownBorder.RemoveHandler(System.Windows.Controls.ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnDropDownScrollChanged)); }
            if (_clearButton is not null) { _clearButton.Click -= OnClearButtonClick; }

            base.OnApplyTemplate();

            _dropDownBorder = GetTemplateChild(PartDropDownBorder) as FrameworkElement;
            _searchTextBox = GetTemplateChild(PartSearchTextBox) as System.Windows.Controls.TextBox;
            _clearButton = GetTemplateChild(PartClearButton) as ButtonBase;

            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            _dropDownBorder?.AddHandler(System.Windows.Controls.ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnDropDownScrollChanged));
            if (_clearButton is not null) { _clearButton.Click += OnClearButtonClick; }

            UpdateHasSelection();
        }

        /// <inheritdoc />
        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            UpdateHasSelection();
        }

        /// <inheritdoc />
        protected override void OnDropDownOpened(EventArgs e)
        {
            base.OnDropDownOpened(e);

            if (IsSearchEnabled && _searchTextBox is not null)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    _searchTextBox.Focus();
                    _searchTextBox.SelectAll();
                }));
            }

            ScheduleLoadMoreCheck();
        }

        /// <inheritdoc />
        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);

            if (ClearSearchOnClose && !string.IsNullOrEmpty(SearchText)) { SetCurrentValue(SearchTextProperty, string.Empty); }
        }

        /// <summary>Cập nhật <see cref="HasSelection"/>; lớp con ghi đè khi có kiểu chọn riêng.</summary>
        protected virtual void UpdateHasSelection()
        {
            HasSelection = SelectedItem is not null || (IsEditable && !string.IsNullOrEmpty(Text));
        }

        /// <summary>Xóa lựa chọn (nút x). Lớp con ghi đè khi có kiểu chọn riêng.</summary>
        public virtual void ClearSelection()
        {
            SetCurrentValue(SelectedItemProperty, null);
            if (IsEditable) { SetCurrentValue(TextProperty, string.Empty); }
        }

        private void OnClearButtonClick(object sender, RoutedEventArgs e)
        {
            ClearSelection();
            e.Handled = true;
        }

        #endregion

        #region Search implementation

        private static void OnSearchSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBox comboBox) { comboBox.ApplySearchFilter(); }
        }

        /// <summary>Thuộc tính dùng để so khớp khi tìm: <see cref="SearchMemberPath"/> hoặc <see cref="ItemsControl.DisplayMemberPath"/>.</summary>
        protected string? EffectiveSearchPath => string.IsNullOrWhiteSpace(SearchMemberPath) ? DisplayMemberPath : SearchMemberPath;

        /// <summary>Áp (hoặc gỡ) bộ lọc phía client theo <see cref="SearchText"/>.</summary>
        protected virtual void ApplySearchFilter()
        {
            bool shouldFilter = IsSearchEnabled && IsClientFilterEnabled && !string.IsNullOrWhiteSpace(SearchText);

            if (!Items.CanFilter) { return; }

            if (shouldFilter)
            {
                Items.Filter = FilterItem;
                _isFilterAttached = true;
            }
            else if (_isFilterAttached)
            {
                Items.Filter = null;
                _isFilterAttached = false;
            }
        }

        /// <summary>Mục có khớp chữ tìm kiếm không. Mục đang chọn luôn được giữ lại để không mất lựa chọn.</summary>
        protected virtual bool FilterItem(object item)
        {
            if (ReferenceEquals(item, SelectedItem)) { return true; }

            return MatchesSearch(LoadMoreHelper.GetItemText(item, EffectiveSearchPath), SearchText);
        }

        /// <summary>So khớp không phân biệt hoa thường và dấu tiếng Việt ("ha noi" khớp "Hà Nội").</summary>
        protected static bool MatchesSearch(string text, string? search)
        {
            if (string.IsNullOrWhiteSpace(search)) { return true; }

            return RemoveDiacritics(text).Contains(RemoveDiacritics(search.Trim()), StringComparison.OrdinalIgnoreCase);
        }

        private static string RemoveDiacritics(string value)
        {
            string normalized = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);

            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) { continue; }
                builder.Append(c switch { 'đ' => 'd', 'Đ' => 'D', _ => c });
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }

        #endregion

        #region LoadMore implementation

        private static void OnLoadMoreStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBox comboBox && e.Property == IsLoadingMoreProperty && e.NewValue is false) { comboBox.ScheduleLoadMoreCheck(); }
        }

        private void OnDropDownScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            System.Windows.Controls.ScrollViewer? scrollViewer = LoadMoreHelper.GetListScrollViewer(e);
            if (scrollViewer is null) { return; }
            if (e.VerticalChange == 0 && e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0) { return; }

            TryLoadMore(scrollViewer);
        }

        /// <summary>ScrollViewer của danh sách để kiểm tra vị trí cuộn. Lớp con (GridComboBox) ghi đè.</summary>
        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        protected virtual System.Windows.Controls.ScrollViewer? GetLoadMoreScrollViewer() => GetTemplateChild(PartDropDownScrollViewer) as System.Windows.Controls.ScrollViewer;

        /// <summary>Kiểm tra lại sau khi bố cục xong (mở danh sách, tải xong một lượt).</summary>
        protected void ScheduleLoadMoreCheck()
        {
            if (!IsLoadMoreEnabled || !IsDropDownOpen) { return; }

            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
                System.Windows.Controls.ScrollViewer? scrollViewer = GetLoadMoreScrollViewer();
                if (scrollViewer is not null) { TryLoadMore(scrollViewer); }
                else if (!HasItems) { RequestLoadMore(); }
            }));
        }

        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        private void TryLoadMore(System.Windows.Controls.ScrollViewer scrollViewer)
        {
            if (!IsDropDownOpen) { return; }
            if (!LoadMoreHelper.IsNearEnd(scrollViewer, LoadMoreThreshold)) { return; }

            RequestLoadMore();
        }

        /// <summary>
        /// Yêu cầu tải thêm ngay (bỏ qua vị trí cuộn). Không làm gì nếu LoadMore tắt, đang tải hoặc đã hết dữ liệu.
        /// </summary>
        public void RequestLoadMore()
        {
            if (!IsLoadMoreEnabled || !HasMoreItems || IsLoadingMore) { return; }

            SetCurrentValue(IsLoadingMoreProperty, true);
            RaiseEvent(new RoutedEventArgs(LoadMoreEvent, this));

            object? parameter = LoadMoreCommandParameter ?? SearchText;
            if (LoadMoreCommand?.CanExecute(parameter) == true) { LoadMoreCommand.Execute(parameter); }
        }

        #endregion
    }
}
