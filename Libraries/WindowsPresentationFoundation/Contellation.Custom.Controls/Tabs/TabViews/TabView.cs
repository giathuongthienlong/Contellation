namespace Contellation.Custom.Controls
{
    // Đổi lớp cha (mục 4): TabView trước là lớp rỗng kế thừa TabControl gốc; nay kế thừa TabControl kéo-thả của thư viện
    // để TabView có sẵn đổi thứ tự / kéo sang control khác / tách cửa sổ. Không đổi API (vẫn là một TabControl).
    public class TabView : TabControl
    {
        static TabView()
        {
            // Dùng chung style của TabControl kéo-thả (không có TabView.xaml riêng).
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TabView), new FrameworkPropertyMetadata(typeof(TabControl)));
        }

        protected override DependencyObject GetContainerForItemOverride() => new TabViewItem();
    }
}
