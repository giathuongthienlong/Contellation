using Contellation.Custom.Helpers;
using Contellation.Custom.Interops;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    public sealed class ToastWindow : System.Windows.Window
    {
        internal Panel ToastPanel { get; set; }

        internal ToastWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;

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

        internal void Init()
        {
            var desktopWorkingArea = SystemParameters.WorkArea;
            Height = desktopWorkingArea.Height;
            Left = desktopWorkingArea.Right - Width;
            Top = 0;
        }

        protected override void OnSourceInitialized(EventArgs e)
            => InteropMethods.IntDestroyMenu(this.GetHwndSource().CreateHandleRef());
    }
}
