using Contellation.Custom.Enums.Control.Boxes;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// ComboBox chọn nhiều: mỗi mục có một ô đánh dấu, có dòng "Chọn tất cả", hiển thị các mục đã chọn dạng chữ, chip hoặc số lượng.
    /// Kế thừa tìm kiếm và LoadMore của <see cref="ComboBox"/>.
    /// </summary>
    /// <remarks>
    /// Danh sách đã chọn nằm ở <see cref="SelectedItems"/> (binding hai chiều với một <see cref="IList"/> của ViewModel,
    /// ví dụ <c>ObservableCollection&lt;T&gt;</c>). <see cref="System.Windows.Controls.Primitives.Selector.SelectedItem"/> của lớp cha không dùng.
    /// </remarks>
    /// <example>
    /// <code>
    /// &lt;ui:CheckComboBox ItemsSource="{Binding Cities}" DisplayMemberPath="Name"
    ///                   SelectedItems="{Binding SelectedCities}" DisplayMode="Chips"
    ///                   IsSelectAllEnabled="True" IsSearchEnabled="True"
    ///                   ui:Element.PlaceholderEnabled="True" ui:Element.Placeholder="Chọn thành phố" /&gt;
    /// </code>
    /// </example>
    public class CheckComboBox : ComboBox
    {
        private IList? _observedList;
        private bool _isSyncing;

        /// <summary>Lệnh bỏ chọn một mục (nút x trên chip). Tham số: mục cần bỏ.</summary>
        public static readonly RoutedCommand UncheckItemCommand = new RoutedCommand(nameof(UncheckItemCommand), typeof(CheckComboBox));

        /// <summary>Lệnh chọn/bỏ chọn tất cả các mục đang hiển thị (dòng "Chọn tất cả").</summary>
        public static readonly RoutedCommand ToggleSelectAllCommand = new RoutedCommand(nameof(ToggleSelectAllCommand), typeof(CheckComboBox));

        /// <summary>Dùng style mặc định riêng của <see cref="CheckComboBox"/>.</summary>
        static CheckComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CheckComboBox), new FrameworkPropertyMetadata(typeof(CheckComboBox)));
            IsTextSearchEnabledProperty.OverrideMetadata(typeof(CheckComboBox), new FrameworkPropertyMetadata(false));
            IsEditableProperty.OverrideMetadata(typeof(CheckComboBox), new FrameworkPropertyMetadata(false, null, (_, _) => false));
        }

        /// <summary>Khởi tạo <see cref="CheckComboBox"/> với danh sách chọn rỗng.</summary>
        public CheckComboBox()
        {
            SetCurrentValue(SelectedItemsProperty, new ObservableCollection<object>());

            CommandBindings.Add(new CommandBinding(UncheckItemCommand, (_, e) =>
            {
                if (e.Parameter is not null) { SetItemChecked(e.Parameter, false); }
                e.Handled = true;
            }));
            CommandBindings.Add(new CommandBinding(ToggleSelectAllCommand, (_, e) =>
            {
                if (IsAllSelected == true) { UnselectAllItems(); } else { SelectAllItems(); }
                e.Handled = true;
            }));
        }

        #region Properties

        /// <summary>
        /// Các mục đang chọn. Binding hai chiều tới một <see cref="IList"/> của ViewModel; control thêm/bớt trực tiếp vào danh sách đó
        /// và theo dõi thay đổi nếu danh sách cài <see cref="INotifyCollectionChanged"/>.
        /// </summary>
        public IList? SelectedItems
        {
            get => (IList?)GetValue(SelectedItemsProperty);
            set => SetValue(SelectedItemsProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SelectedItems"/>.</summary>
        public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(nameof(SelectedItems),
            typeof(IList), typeof(CheckComboBox), new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemsPropertyChanged));

        /// <summary>Cách hiển thị các mục đã chọn trong ô: <c>Text</c> (mặc định), <c>Chips</c>, <c>Count</c>.</summary>
        public CheckComboBoxDisplayMode DisplayMode
        {
            get => (CheckComboBoxDisplayMode)GetValue(DisplayModeProperty);
            set => SetValue(DisplayModeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="DisplayMode"/>.</summary>
        public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(nameof(DisplayMode),
            typeof(CheckComboBoxDisplayMode), typeof(CheckComboBox), new PropertyMetadata(CheckComboBoxDisplayMode.Text, (d, _) => ((CheckComboBox)d).UpdateSelectionText()));

        /// <summary>Dấu phân cách khi <see cref="DisplayMode"/> = Text. Mặc định ", ".</summary>
        public string Separator
        {
            get => (string)GetValue(SeparatorProperty);
            set => SetValue(SeparatorProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Separator"/>.</summary>
        public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(nameof(Separator),
            typeof(string), typeof(CheckComboBox), new PropertyMetadata(", ", (d, _) => ((CheckComboBox)d).UpdateSelectionText()));

        /// <summary>
        /// Định dạng khi <see cref="DisplayMode"/> = Count, <c>{0}</c> là số mục. Mặc định "{0} mục đã chọn".
        /// </summary>
        public string CountFormat
        {
            get => (string)GetValue(CountFormatProperty);
            set => SetValue(CountFormatProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CountFormat"/>.</summary>
        public static readonly DependencyProperty CountFormatProperty = DependencyProperty.Register(nameof(CountFormat),
            typeof(string), typeof(CheckComboBox), new PropertyMetadata("{0} mục đã chọn", (d, _) => ((CheckComboBox)d).UpdateSelectionText()));

        /// <summary>Chuỗi hiển thị các mục đã chọn (theo <see cref="DisplayMode"/>). Chỉ đọc, dùng cho template hoặc binding.</summary>
        public string SelectionText
        {
            get => (string)GetValue(SelectionTextProperty);
            private set => SetValue(SelectionTextPropertyKey, value);
        }

        private static readonly DependencyPropertyKey SelectionTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(SelectionText),
            typeof(string), typeof(CheckComboBox), new PropertyMetadata(string.Empty));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="SelectionText"/>.</summary>
        public static readonly DependencyProperty SelectionTextProperty = SelectionTextPropertyKey.DependencyProperty;

        /// <summary>Số mục đã chọn. Chỉ đọc.</summary>
        public int SelectedCount
        {
            get => (int)GetValue(SelectedCountProperty);
            private set => SetValue(SelectedCountPropertyKey, value);
        }

        private static readonly DependencyPropertyKey SelectedCountPropertyKey = DependencyProperty.RegisterReadOnly(nameof(SelectedCount),
            typeof(int), typeof(CheckComboBox), new PropertyMetadata(0));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="SelectedCount"/>.</summary>
        public static readonly DependencyProperty SelectedCountProperty = SelectedCountPropertyKey.DependencyProperty;

        /// <summary>Hiện dòng "Chọn tất cả" ở đầu danh sách. Mặc định <see langword="true"/>.</summary>
        public bool IsSelectAllEnabled
        {
            get => (bool)GetValue(IsSelectAllEnabledProperty);
            set => SetValue(IsSelectAllEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsSelectAllEnabled"/>.</summary>
        public static readonly DependencyProperty IsSelectAllEnabledProperty = DependencyProperty.Register(nameof(IsSelectAllEnabled),
            typeof(bool), typeof(CheckComboBox), new PropertyMetadata(true));

        /// <summary>Nội dung dòng "Chọn tất cả". Mặc định "Chọn tất cả".</summary>
        public object? SelectAllContent
        {
            get => GetValue(SelectAllContentProperty);
            set => SetValue(SelectAllContentProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SelectAllContent"/>.</summary>
        public static readonly DependencyProperty SelectAllContentProperty = DependencyProperty.Register(nameof(SelectAllContent),
            typeof(object), typeof(CheckComboBox), new PropertyMetadata("Chọn tất cả"));

        /// <summary>
        /// Trạng thái "Chọn tất cả" theo các mục đang hiển thị: <see langword="true"/> = tất cả, <see langword="false"/> = không mục nào,
        /// <see langword="null"/> = một phần. Chỉ đọc.
        /// </summary>
        public bool? IsAllSelected
        {
            get => (bool?)GetValue(IsAllSelectedProperty);
            private set => SetValue(IsAllSelectedPropertyKey, value);
        }

        private static readonly DependencyPropertyKey IsAllSelectedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsAllSelected),
            typeof(bool?), typeof(CheckComboBox), new PropertyMetadata(false));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="IsAllSelected"/>.</summary>
        public static readonly DependencyProperty IsAllSelectedProperty = IsAllSelectedPropertyKey.DependencyProperty;

        /// <summary>Sự kiện phát khi danh sách mục đã chọn thay đổi.</summary>
        public event RoutedEventHandler SelectedItemsChanged
        {
            add => AddHandler(SelectedItemsChangedEvent, value);
            remove => RemoveHandler(SelectedItemsChangedEvent, value);
        }

        /// <summary>Định danh sự kiện <see cref="SelectedItemsChanged"/>.</summary>
        public static readonly RoutedEvent SelectedItemsChangedEvent = EventManager.RegisterRoutedEvent(nameof(SelectedItemsChanged),
            RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(CheckComboBox));

        #endregion

        #region Public methods

        /// <summary>Chọn tất cả các mục đang hiển thị (sau khi lọc tìm kiếm).</summary>
        public void SelectAllItems()
        {
            IList? list = EnsureList();
            _isSyncing = true;
            try
            {
                foreach (object item in Items)
                {
                    if (!list.Contains(item)) { list.Add(item); }
                }
            }
            finally { _isSyncing = false; }

            OnSelectionListChanged();
        }

        /// <summary>Bỏ chọn tất cả các mục đang hiển thị (sau khi lọc tìm kiếm).</summary>
        public void UnselectAllItems()
        {
            IList list = EnsureList();
            _isSyncing = true;
            try
            {
                foreach (object item in Items) { list.Remove(item); }
            }
            finally { _isSyncing = false; }

            OnSelectionListChanged();
        }

        /// <summary>Bỏ chọn mọi mục (kể cả mục đang bị ẩn do tìm kiếm).</summary>
        public override void ClearSelection()
        {
            if (SelectedItems is null || SelectedItems.Count == 0) { return; }

            _isSyncing = true;
            try { SelectedItems.Clear(); }
            finally { _isSyncing = false; }

            OnSelectionListChanged();
        }

        /// <summary>Mục có đang được chọn không.</summary>
        public bool IsItemChecked(object? item) => LoadMoreHelper.Contains(SelectedItems, item);

        /// <summary>Chọn hoặc bỏ chọn một mục.</summary>
        public void SetItemChecked(object item, bool isChecked)
        {
            IList list = EnsureList();
            if (list.Contains(item) == isChecked) { return; }

            _isSyncing = true;
            try
            {
                if (isChecked) { list.Add(item); } else { list.Remove(item); }
            }
            finally { _isSyncing = false; }

            OnSelectionListChanged();
        }

        #endregion

        #region Overrides

        /// <inheritdoc />
        protected override DependencyObject GetContainerForItemOverride() => new CheckComboBoxItem();

        /// <inheritdoc />
        protected override bool IsItemItsOwnContainerOverride(object item) => item is CheckComboBoxItem;

        /// <inheritdoc />
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            if (element is CheckComboBoxItem container)
            {
                container.Owner = this;
                container.SetCurrentValue(CheckComboBoxItem.IsCheckedProperty, IsItemChecked(item));
            }
        }

        /// <inheritdoc />
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            UpdateAllSelectedState();
        }

        /// <inheritdoc />
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            // Đang đóng: mũi tên lên/xuống mở danh sách thay vì đổi SelectedItem của ComboBox gốc.
            if (!IsDropDownOpen && (e.Key is Key.Up or Key.Down) && Keyboard.Modifiers == ModifierKeys.None)
            {
                SetCurrentValue(IsDropDownOpenProperty, true);
                e.Handled = true;
                return;
            }

            // Đang mở: Space / Enter trên một mục thì đánh dấu mục đó, không đóng danh sách.
            if (IsDropDownOpen && (e.Key is Key.Space or Key.Enter) && e.OriginalSource is CheckComboBoxItem focusedItem)
            {
                focusedItem.Toggle();
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        /// <inheritdoc />
        protected override void UpdateHasSelection()
        {
            HasSelection = SelectedItems is { Count: > 0 };
        }

        /// <summary>Mục đang chọn của lớp cha không dùng trong chế độ chọn nhiều, nên mọi mục đều được giữ khi lọc theo chữ.</summary>
        protected override bool FilterItem(object item) => MatchesSearch(LoadMoreHelper.GetItemText(item, EffectiveSearchPath), SearchText);

        #endregion

        #region Sync

        internal void OnContainerToggled(CheckComboBoxItem container, bool isChecked)
        {
            object? item = ItemContainerGenerator.ItemFromContainer(container);
            if (item is null || item == DependencyProperty.UnsetValue) { return; }

            SetItemChecked(item, isChecked);
        }

        private IList EnsureList()
        {
            if (SelectedItems is null) { SetCurrentValue(SelectedItemsProperty, new ObservableCollection<object>()); }
            return SelectedItems!;
        }

        private static void OnSelectedItemsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var comboBox = (CheckComboBox)d;

            if (comboBox._observedList is INotifyCollectionChanged oldNotify) { oldNotify.CollectionChanged -= comboBox.OnObservedListChanged; }

            comboBox._observedList = e.NewValue as IList;

            if (comboBox._observedList is INotifyCollectionChanged newNotify) { newNotify.CollectionChanged += comboBox.OnObservedListChanged; }

            comboBox.OnSelectionListChanged();
        }

        private void OnObservedListChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_isSyncing) { return; }
            OnSelectionListChanged();
        }

        private void OnSelectionListChanged()
        {
            foreach (object item in Items)
            {
                if (ItemContainerGenerator.ContainerFromItem(item) is CheckComboBoxItem container)
                {
                    container.SetCurrentValue(CheckComboBoxItem.IsCheckedProperty, IsItemChecked(item));
                }
            }

            UpdateSelectionText();
            UpdateAllSelectedState();
            UpdateHasSelection();
            RaiseEvent(new RoutedEventArgs(SelectedItemsChangedEvent, this));
        }

        private void UpdateSelectionText()
        {
            int count = SelectedItems?.Count ?? 0;
            SelectedCount = count;

            if (count == 0) { SelectionText = string.Empty; return; }

            SelectionText = DisplayMode == CheckComboBoxDisplayMode.Count
                ? string.Format(CountFormat ?? "{0}", count)
                : string.Join(Separator ?? ", ", SelectedItems!.Cast<object>().Select(item => LoadMoreHelper.GetItemText(item, DisplayMemberPath)));
        }

        private void UpdateAllSelectedState()
        {
            int visible = 0;
            int checkedCount = 0;

            foreach (object item in Items)
            {
                visible++;
                if (IsItemChecked(item)) { checkedCount++; }
            }

            IsAllSelected = checkedCount == 0 ? false : checkedCount == visible ? true : null;
        }

        /// <inheritdoc />
        protected override void ApplySearchFilter()
        {
            base.ApplySearchFilter();
            UpdateAllSelectedState();
        }

        #endregion
    }

    /// <summary>
    /// Mục của <see cref="CheckComboBox"/>: bấm để đánh dấu/bỏ đánh dấu, không đóng danh sách xổ xuống.
    /// </summary>
    public class CheckComboBoxItem : ComboBoxItem
    {
        /// <summary>Dùng style mặc định riêng của <see cref="CheckComboBoxItem"/>.</summary>
        static CheckComboBoxItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CheckComboBoxItem), new FrameworkPropertyMetadata(typeof(CheckComboBoxItem)));
        }

        internal CheckComboBox? Owner { get; set; }

        /// <summary>Mục đang được đánh dấu.</summary>
        public bool IsChecked
        {
            get => (bool)GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsChecked"/>.</summary>
        public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked),
            typeof(bool), typeof(CheckComboBoxItem), new PropertyMetadata(false));

        /// <summary>Đảo trạng thái đánh dấu và báo cho <see cref="CheckComboBox"/>.</summary>
        public void Toggle()
        {
            bool newValue = !IsChecked;
            SetCurrentValue(IsCheckedProperty, newValue);
            Owner?.OnContainerToggled(this, newValue);
        }

        /// <summary>Chặn hành vi chọn-và-đóng của ComboBoxItem gốc.</summary>
        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        /// <summary>Bấm chuột: đảo trạng thái đánh dấu, giữ danh sách mở.</summary>
        protected override void OnMouseLeftButtonUp(System.Windows.Input.MouseButtonEventArgs e)
        {
            if (IsMouseOver) { Toggle(); }
            e.Handled = true;
        }
    }
}
