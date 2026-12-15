namespace Contellation.Custom.Controls
{
    // Đổi lớp cha (mục 4): kế thừa TabItem kéo-thả của thư viện (IsClosable/IsDraggable, nút đóng) thay cho TabItem gốc; dùng chung style TabItem.
    public class TabViewItem : TabItem
    {
        static TabViewItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TabViewItem), new FrameworkPropertyMetadata(typeof(TabItem)));
        }
    }
}
