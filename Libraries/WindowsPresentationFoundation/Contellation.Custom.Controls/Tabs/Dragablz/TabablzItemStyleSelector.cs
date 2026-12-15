using System.Windows.Controls;

namespace Contellation.Custom.Controls.Dragablz
{
    // Ghi chú: thư viện nay có Contellation.Custom.Controls.TabControl/TabItem (TabControl kéo-thả mới, mục 4) cùng namespace,
    // nên các tham chiếu TabControl/TabItem trong file này được ghi rõ System.Windows.Controls.* để Dragablz giữ nguyên hành vi cũ.
    /// <summary>
    /// Selects style to apply to a <see cref="DragablzItem"/> according to the tab item content itself.
    /// </summary>
    public class TabablzItemStyleSelector : StyleSelector
    {
        private readonly Style _defaultHeaderItemStyle;
        private readonly Style _customHeaderItemStyle;

        public TabablzItemStyleSelector(Style defaultHeaderItemStyle, Style customHeaderItemStyle)
        {
            _defaultHeaderItemStyle = defaultHeaderItemStyle;
            _customHeaderItemStyle = customHeaderItemStyle;
        }

        public override Style SelectStyle(object item, DependencyObject container)
        {
            if (item is System.Windows.Controls.TabItem) return _defaultHeaderItemStyle;

            return _customHeaderItemStyle;
        }
    }
}
