namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Creates a hyperlink to web pages, files, email addresses, locations in the same page, or anything else a URL can address.
    /// </summary>
    /// <example>
    /// <code lang="xml">
    /// &lt;ui:Anchor
    ///     NavigateUri="https://www.google.com/" /&gt;
    /// </code>
    /// </example>
    public class AnchorButton : HyperlinkButton 
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static AnchorButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(AnchorButton), new FrameworkPropertyMetadata(typeof(AnchorButton)));
        }
    }
}
