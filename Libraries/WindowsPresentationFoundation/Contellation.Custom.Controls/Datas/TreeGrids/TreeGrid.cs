using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace Contellation.Custom.Controls
{
    /*
        TreeGrid — cây nhiều cột (tree-list): mỗi nút là một hàng, các cột theo GridViewColumn (giống ListView/GridView).

        Viết lại (rà soát controls): bản cũ kế thừa Selector, không có template (TreeGrid.xaml trống) và thêm Header
        nào cũng ném NotImplementedException → control không dùng được. Nay kế thừa TreeView (chọn/mở rộng/bàn phím có sẵn)
        + GridViewRowPresenter cho từng hàng, GridViewHeaderRowPresenter cho tiêu đề cột.
        Đổi lớp cơ sở Selector → TreeView là thay đổi phá vỡ nhưng bản cũ không chạy được nên không ảnh hưởng người dùng.

        Dùng:
            <ui:TreeGrid ItemsSource="{Binding Nodes}" ChildrenPath="Children">
                <ui:TreeGrid.Columns>
                    <GridViewColumn Header="Tên" Width="220" DisplayMemberBinding="{Binding Name}" />
                    <GridViewColumn Header="Kích thước" Width="100" DisplayMemberBinding="{Binding Size}" />
                </ui:TreeGrid.Columns>
            </ui:TreeGrid>
        Cột đầu tiên dùng DisplayMemberBinding sẽ tự có nút mở rộng + thụt lề theo cấp (TreeGridExpander).
    */
    [ContentProperty(nameof(Columns))]
    public class TreeGrid : TreeView
    {
        // Thêm: DefaultStyleKey để dùng template TreeGrid.xaml (thiếu thì lấy style TreeView).
        static TreeGrid()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeGrid), new FrameworkPropertyMetadata(typeof(TreeGrid)));
        }

        /// <summary>Các cột (GridViewColumn) của lưới; dùng chung cho tiêu đề và mọi hàng.</summary>
        public GridViewColumnCollection Columns { get; } = new();

        // Thêm: đường dẫn thuộc tính con (vd "Children") — tự tạo HierarchicalDataTemplate, khỏi phải viết ItemTemplate.
        public static readonly DependencyProperty ChildrenPathProperty = DependencyProperty.Register(
            nameof(ChildrenPath), typeof(string), typeof(TreeGrid), new PropertyMetadata(null, OnChildrenPathChanged));

        /// <summary>Tên thuộc tính chứa danh sách con của mỗi nút (vd "Children").</summary>
        public string? ChildrenPath
        {
            get => (string?)GetValue(ChildrenPathProperty);
            set => SetValue(ChildrenPathProperty, value);
        }

        // Thêm: độ thụt lề mỗi cấp (px) cho cột có nút mở rộng.
        public static readonly DependencyProperty IndentProperty = DependencyProperty.Register(
            nameof(Indent), typeof(double), typeof(TreeGrid), new PropertyMetadata(16d));

        public double Indent
        {
            get => (double)GetValue(IndentProperty);
            set => SetValue(IndentProperty, value);
        }

        // Giữ để tương thích: API cũ "Headers" (chưa từng chạy được). Nay mỗi TreeGridHeader được đồng bộ thành một
        // GridViewColumn (Header = Title) thay vì ném NotImplementedException.
#pragma warning disable CS0618 // nameof(Headers) của chính API cũ — không phải dùng nhầm.
        public static readonly DependencyProperty HeadersProperty = DependencyProperty.Register(
            nameof(Headers), typeof(ObservableCollection<TreeGridHeader>), typeof(TreeGrid), new PropertyMetadata(null, OnHeadersPropertyChanged));
#pragma warning restore CS0618

        [Bindable(true)]
        [Obsolete("Dùng TreeGrid.Columns (GridViewColumn) — hỗ trợ độ rộng, CellTemplate, DisplayMemberBinding.")]
        public ObservableCollection<TreeGridHeader>? Headers
        {
            get => GetValue(HeadersProperty) as ObservableCollection<TreeGridHeader>;
            set => SetValue(HeadersProperty, value);
        }

        private readonly List<GridViewColumn> _headerColumns = new();

        public TreeGrid()
        {
            Columns.CollectionChanged += (_, _) => PrepareExpanderColumn();
        }

        protected override DependencyObject GetContainerForItemOverride() => new TreeGridItem();

        protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeGridItem;

        private static void OnChildrenPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var grid = (TreeGrid)d;
            // Chỉ tự tạo khi người dùng chưa tự đặt ItemTemplate (giá trị local thắng).
            if (e.NewValue is string path && !string.IsNullOrWhiteSpace(path))
            {
                if (grid.ReadLocalValue(ItemTemplateProperty) == DependencyProperty.UnsetValue || grid.ItemTemplate is HierarchicalDataTemplate { DataType: null })
                {
                    grid.SetCurrentValue(ItemTemplateProperty, new HierarchicalDataTemplate { ItemsSource = new Binding(path) });
                }
            }
        }

        // Cột đầu tiên chỉ có DisplayMemberBinding → thay bằng CellTemplate có TreeGridExpander + TextBlock,
        // để người dùng không phải tự viết template thụt lề/nút mở rộng.
        private void PrepareExpanderColumn()
        {
            if (Columns.Count == 0) return;
            var first = Columns[0];
            if (first.CellTemplate != null || first.CellTemplateSelector != null || first.DisplayMemberBinding == null) return;

            var panel = new FrameworkElementFactory(typeof(StackPanel));
            panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            panel.AppendChild(new FrameworkElementFactory(typeof(TreeGridExpander)));
            var text = new FrameworkElementFactory(typeof(System.Windows.Controls.TextBlock));
            text.SetBinding(System.Windows.Controls.TextBlock.TextProperty, first.DisplayMemberBinding);
            text.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            panel.AppendChild(text);

            // DisplayMemberBinding được ưu tiên hơn CellTemplate → phải gỡ để template có hiệu lực.
            first.DisplayMemberBinding = null;
            first.CellTemplate = new DataTemplate { VisualTree = panel };
        }

        private static void OnHeadersPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var grid = (TreeGrid)d;
            if (e.OldValue is ObservableCollection<TreeGridHeader> oldHeaders) oldHeaders.CollectionChanged -= grid.OnHeadersCollectionChanged;
            if (e.NewValue is ObservableCollection<TreeGridHeader> newHeaders) newHeaders.CollectionChanged += grid.OnHeadersCollectionChanged;
            grid.SyncHeaders();
        }

        private void OnHeadersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => SyncHeaders();

        // Đồng bộ Headers (API cũ) → Columns: gỡ các cột đã tạo từ Headers rồi tạo lại theo thứ tự.
        private void SyncHeaders()
        {
            foreach (var column in _headerColumns) Columns.Remove(column);
            _headerColumns.Clear();
#pragma warning disable CS0618 // Đọc API cũ để đồng bộ là có chủ ý.
            if (Headers == null) return;
            foreach (var header in Headers)
#pragma warning restore CS0618
            {
                var column = new GridViewColumn { Header = header.Title };
                _headerColumns.Add(column);
                Columns.Add(column);
            }
        }
    }
}
