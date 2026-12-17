using Contellation.Custom.Enums.Control;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    /// <summary>Cửa sổ trong suốt, luôn trên cùng chứa Toast mức màn hình (Toast.ShowGlobal / *Global).</summary>
    public sealed class ToastWindow : System.Windows.Window
    {
        // Thêm: chiều rộng mặc định trong code — trước đây chỉ có trong style, nếu style chưa áp dụng thì Width = NaN → Left = NaN.
        private const double DefaultWidth = 360;

        internal Panel ToastPanel { get; set; }

        // Thêm: DefaultStyleKey để style DefaultToastWindowStyle trong Toast.xaml được dùng (Window con không tự nhận style ngầm định).
        static ToastWindow()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ToastWindow), new FrameworkPropertyMetadata(typeof(ToastWindow)));
        }

        internal ToastWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            // Thêm: các giá trị nền tảng đặt sẵn trong code (không phụ thuộc style) để cửa sổ không cướp focus / không hiện taskbar.
            Background = Brushes.Transparent;
            ShowActivated = false;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = DefaultWidth;

            ToastPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Top
            };

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                IsInertiaEnabled = true,
                Content = ToastPanel
            };
        }

        // Đổi: nhận vị trí (trước đây cố định góc phải, Top = 0 thay vì đỉnh vùng làm việc → lệch khi taskbar ở trên).
        internal void Init(ToastPosition position = ToastPosition.TopRight)
        {
            var area = SystemParameters.WorkArea;
            var width = double.IsNaN(Width) ? DefaultWidth : Width;
            Height = area.Height;
            Top = area.Top;
            Left = position switch
            {
                ToastPosition.TopLeft or ToastPosition.BottomLeft => area.Left,
                ToastPosition.TopCenter or ToastPosition.BottomCenter => area.Left + (area.Width - width) / 2,
                _ => area.Right - width
            };
            ToastPanel.VerticalAlignment = position is ToastPosition.BottomLeft or ToastPosition.BottomRight or ToastPosition.BottomCenter
                ? VerticalAlignment.Bottom
                : VerticalAlignment.Top;
        }

        // Xoá: OnSourceInitialized gọi InteropMethods.IntDestroyMenu(this.GetHwndSource().CreateHandleRef()) —
        // CreateHandleRef không tồn tại trong thư viện (không biên dịch được) và DestroyMenu cần HMENU chứ không phải HWND
        // của cửa sổ nên lời gọi vốn không có tác dụng. Cửa sổ WindowStyle=None, ShowActivated=False không cần bỏ menu hệ thống.
    }
}
