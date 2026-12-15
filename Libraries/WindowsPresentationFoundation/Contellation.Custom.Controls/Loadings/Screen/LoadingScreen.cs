namespace Contellation.Custom.Controls
{
    public class LoadingScreen : System.Windows.Controls.ContentControl 
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static LoadingScreen()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(LoadingScreen), new FrameworkPropertyMetadata(typeof(LoadingScreen)));
        }
    }
}
