using Contellation.Custom.Enums.Control;
using System.Windows;

namespace Contellation.Custom.Controls
{
    // TextBlock có thêm bậc chữ FontTypography; cỡ/độ đậm do DefaultUiTextBlockStyle (TextBlock.xaml) áp theo giá trị này.
    public class TextBlock : System.Windows.Controls.TextBlock
    {
        public FontTypography FontTypography
        {
            get { return (FontTypography)GetValue(FontTypographyProperty); }
            set { SetValue(FontTypographyProperty, value); }
        }
        public static readonly DependencyProperty FontTypographyProperty = DependencyProperty.Register(nameof(FontTypography),
            typeof(FontTypography), typeof(TextBlock), new PropertyMetadata(FontTypography.Body));
    }
}
