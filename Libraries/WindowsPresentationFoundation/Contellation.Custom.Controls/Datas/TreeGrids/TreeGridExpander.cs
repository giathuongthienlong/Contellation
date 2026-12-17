using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Contellation.Custom.Controls
{
    // Thêm: nút mở rộng + thụt lề theo cấp cho cột đầu của TreeGrid (tự gắn khi cột đầu dùng DisplayMemberBinding,
    // hoặc đặt tay trong CellTemplate: <ui:TreeGridExpander/>).
    public class TreeGridExpander : ToggleButton
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): s_hiddenWhenFalse → _hiddenWhenFalse. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly IValueConverter _hiddenWhenFalse = new BoolToHiddenConverter();

        static TreeGridExpander()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeGridExpander), new FrameworkPropertyMetadata(typeof(TreeGridExpander)));
        }

        public TreeGridExpander()
        {
            Loaded += OnLoaded;
        }

        // Gắn với TreeGridItem chứa nó: IsChecked ↔ IsExpanded, ẩn (giữ chỗ) khi không có con, lề trái = Level × Indent.
        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var item = FindAncestor<TreeGridItem>(this);
            if (item == null) return;
            var grid = FindAncestor<TreeGrid>(item);

            SetBinding(IsCheckedProperty, new Binding(nameof(TreeViewItem.IsExpanded)) { Source = item, Mode = BindingMode.TwoWay });
            // Hidden thay vì Collapsed: nút không có con vẫn giữ chỗ nên chữ các hàng cùng cấp thẳng hàng.
            SetBinding(VisibilityProperty, new Binding(nameof(ItemsControl.HasItems)) { Source = item, Converter = _hiddenWhenFalse });
            Margin = new Thickness(item.Level * (grid?.Indent ?? 16d), 0, 4, 0);
        }

        private static T? FindAncestor<T>(DependencyObject? d) where T : DependencyObject
        {
            d = d == null ? null : VisualTreeHelper.GetParent(d);
            while (d != null && d is not T) d = VisualTreeHelper.GetParent(d);
            return d as T;
        }

        // true → Visible, false → Hidden.
        private sealed class BoolToHiddenConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => value is true ? Visibility.Visible : Visibility.Hidden;

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => Binding.DoNothing;
        }
    }
}
