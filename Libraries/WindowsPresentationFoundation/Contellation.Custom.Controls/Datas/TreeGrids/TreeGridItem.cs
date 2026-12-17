using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    // Viết lại (rà soát controls): bản cũ là lớp rỗng kế thừa Control. Nay là hàng của TreeGrid (TreeViewItem) —
    // template vẽ GridViewRowPresenter theo TreeGrid.Columns rồi tới các hàng con.
    public class TreeGridItem : TreeViewItem
    {
        static TreeGridItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeGridItem), new FrameworkPropertyMetadata(typeof(TreeGridItem)));
        }

        // Thêm (chỉ đọc): cấp của nút (0 = gốc) — dùng để thụt lề cột có nút mở rộng.
        private static readonly DependencyPropertyKey LevelPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Level), typeof(int), typeof(TreeGridItem), new PropertyMetadata(0));

        public static readonly DependencyProperty LevelProperty = LevelPropertyKey.DependencyProperty;

        public int Level => (int)GetValue(LevelProperty);

        protected override DependencyObject GetContainerForItemOverride() => new TreeGridItem();

        protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeGridItem;

        // Hàng con = cấp cha + 1 (tính khi tạo container, không phải dò cây hình ảnh mỗi lần vẽ).
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            if (element is TreeGridItem child) child.SetValue(LevelPropertyKey, Level + 1);
        }
    }
}
