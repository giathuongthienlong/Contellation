using System.Diagnostics;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Button that opens a URL in a web browser.
    /// </summary>
    public class HyperlinkButton : Button
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static HyperlinkButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(HyperlinkButton), new FrameworkPropertyMetadata(typeof(HyperlinkButton)));
        }

        /// <summary> Gets or sets the URL (or application shortcut) to open. </summary>
        public string NavigateUri
        {
            get { return GetValue(NavigateUriProperty) as string ?? string.Empty; }
            set { SetValue(NavigateUriProperty, value); }
        }
        public static readonly DependencyProperty NavigateUriProperty = DependencyProperty.Register(nameof(NavigateUri), typeof(string),
            typeof(HyperlinkButton), new PropertyMetadata(string.Empty));

        protected override void OnClick()
        {
            base.OnClick();
            if (string.IsNullOrEmpty(NavigateUri)) { return; }

            try
            {
                Debug.WriteLine($"INFO | HyperlinkButton clicked, with href: {NavigateUri}", "Core.Libraries.WPF.HyperlinkButton");

                ProcessStartInfo sInfo = new(new Uri(NavigateUri).AbsoluteUri) { UseShellExecute = true };

                _ = Process.Start(sInfo);
            }
            catch (Exception e) { Debug.WriteLine(e); }
        }
    }
}
