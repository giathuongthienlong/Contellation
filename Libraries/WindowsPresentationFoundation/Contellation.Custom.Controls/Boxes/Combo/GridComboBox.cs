using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// ComboBox có danh sách xổ xuống là một bảng (<see cref="System.Windows.Controls.DataGrid"/>): hiển thị nhiều cột,
    /// bấm một dòng để chọn (<see cref="System.Windows.Controls.Primitives.Selector.SelectedItem"/>) rồi đóng.
    /// Kế thừa tìm kiếm và LoadMore của <see cref="ComboBox"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;ui:GridComboBox ItemsSource="{Binding Products}" DisplayMemberPath="Name"
    ///                  SelectedItem="{Binding SelectedProduct}" IsSearchEnabled="True" DropDownWidth="420"&gt;
    ///     &lt;ui:GridComboBox.Columns&gt;
    ///         &lt;DataGridTextColumn Header="Mã" Binding="{Binding Code}" Width="80" /&gt;
    ///         &lt;DataGridTextColumn Header="Tên" Binding="{Binding Name}" Width="*" /&gt;
    ///         &lt;DataGridTextColumn Header="Giá" Binding="{Binding Price, StringFormat=N0}" Width="100" /&gt;
    ///     &lt;/ui:GridComboBox.Columns&gt;
    /// &lt;/ui:GridComboBox&gt;
    /// </code>
    /// </example>
    [TemplatePart(Name = PartDataGrid, Type = typeof(System.Windows.Controls.DataGrid))]
    public class GridComboBox : ComboBox
    {
        /// <summary>Tên phần bảng trong danh sách xổ xuống.</summary>
        protected const string PartDataGrid = "PART_DataGrid";

        private System.Windows.Controls.DataGrid? _dataGrid;

        /// <summary>Dùng style mặc định riêng của <see cref="GridComboBox"/>.</summary>
        static GridComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(GridComboBox), new FrameworkPropertyMetadata(typeof(GridComboBox)));
        }

        /// <summary>Khởi tạo <see cref="GridComboBox"/>.</summary>
        public GridComboBox()
        {
            Columns = new ObservableCollection<DataGridColumn>();
            Columns.CollectionChanged += OnColumnsChanged;
        }

        /// <summary>
        /// Các cột của bảng xổ xuống. Nếu để trống, bảng tự sinh cột theo thuộc tính của mục (<see cref="AutoGenerateColumns"/>).
        /// </summary>
        public ObservableCollection<DataGridColumn> Columns { get; }

        /// <summary>Tự sinh cột khi <see cref="Columns"/> trống. Mặc định <see langword="true"/>.</summary>
        public bool AutoGenerateColumns
        {
            get => (bool)GetValue(AutoGenerateColumnsProperty);
            set => SetValue(AutoGenerateColumnsProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="AutoGenerateColumns"/>.</summary>
        public static readonly DependencyProperty AutoGenerateColumnsProperty = DependencyProperty.Register(nameof(AutoGenerateColumns),
            typeof(bool), typeof(GridComboBox), new PropertyMetadata(true, (d, _) => ((GridComboBox)d).SyncColumns()));

        /// <summary>Chiều rộng danh sách xổ xuống. Mặc định NaN = bằng chiều rộng ô (tối thiểu).</summary>
        public double DropDownWidth
        {
            get => (double)GetValue(DropDownWidthProperty);
            set => SetValue(DropDownWidthProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="DropDownWidth"/>.</summary>
        public static readonly DependencyProperty DropDownWidthProperty = DependencyProperty.Register(nameof(DropDownWidth),
            typeof(double), typeof(GridComboBox), new PropertyMetadata(double.NaN));

        /// <summary>Hiện dòng tiêu đề cột. Mặc định <see langword="true"/>.</summary>
        public bool ShowColumnHeaders
        {
            get => (bool)GetValue(ShowColumnHeadersProperty);
            set => SetValue(ShowColumnHeadersProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowColumnHeaders"/>.</summary>
        public static readonly DependencyProperty ShowColumnHeadersProperty = DependencyProperty.Register(nameof(ShowColumnHeaders),
            typeof(bool), typeof(GridComboBox), new PropertyMetadata(true));

        /// <summary>Bảng bên trong danh sách xổ xuống (sau khi áp template), để tùy biến thêm bằng code.</summary>
        public System.Windows.Controls.DataGrid? DropDownGrid => _dataGrid;

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            if (_dataGrid is not null)
            {
                _dataGrid.PreviewMouseLeftButtonUp -= OnGridMouseUp;
                _dataGrid.PreviewKeyDown -= OnGridKeyDown;
                _dataGrid.Columns.Clear();
            }

            base.OnApplyTemplate();

            _dataGrid = GetTemplateChild(PartDataGrid) as System.Windows.Controls.DataGrid;
            if (_dataGrid is null) { return; }

            _dataGrid.PreviewMouseLeftButtonUp += OnGridMouseUp;
            _dataGrid.PreviewKeyDown += OnGridKeyDown;
            SyncColumns();
        }

        /// <inheritdoc />
        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        protected override System.Windows.Controls.ScrollViewer? GetLoadMoreScrollViewer() => _dataGrid is null ? null : FindDescendant<System.Windows.Controls.ScrollViewer>(_dataGrid);

        /// <inheritdoc />
        protected override void OnDropDownOpened(EventArgs e)
        {
            base.OnDropDownOpened(e);

            if (_dataGrid is null) { return; }

            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                if (SelectedItem is not null) { _dataGrid.ScrollIntoView(SelectedItem); }
                if (!IsSearchEnabled) { _dataGrid.Focus(); }
            }));
        }

        private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e) => SyncColumns();

        private void SyncColumns()
        {
            if (_dataGrid is null) { return; }

            _dataGrid.Columns.Clear();
            foreach (DataGridColumn column in Columns) { _dataGrid.Columns.Add(column); }

            // Có cột khai báo thì không tự sinh thêm cột.
            _dataGrid.AutoGenerateColumns = AutoGenerateColumns && Columns.Count == 0;
        }

        private void OnGridMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is not DependencyObject source) { return; }

            DataGridRow? row = FindAncestor<DataGridRow>(source);
            if (row is null) { return; }

            SetCurrentValue(SelectedItemProperty, row.Item);
            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        private void OnGridKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || _dataGrid?.SelectedItem is null) { return; }

            SetCurrentValue(SelectedItemProperty, _dataGrid.SelectedItem);
            SetCurrentValue(IsDropDownOpenProperty, false);
            e.Handled = true;
        }

        private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            while (current is not null && current is not T)
            {
                current = current is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
            }
            return current as T;
        }

        private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) { return match; }
                T? nested = FindDescendant<T>(child);
                if (nested is not null) { return nested; }
            }
            return null;
        }
    }
}
