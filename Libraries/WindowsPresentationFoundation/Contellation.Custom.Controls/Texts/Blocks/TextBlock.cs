using Contellation.Custom.Enums.Control;
using System.Windows;

namespace Contellation.Custom.Controls
{
    public class TextBlock : System.Windows.Controls.TextBlock
    {
        /// <summary>
        /// Gets or sets the <see cref="FontTypography"/> of the text.
        /// </summary>
        public FontTypography FontTypography
        {
            get { return (FontTypography)GetValue(FontTypographyProperty); }
            set { SetValue(FontTypographyProperty, value); }
        }
        public static readonly DependencyProperty FontTypographyProperty = DependencyProperty.Register(nameof(FontTypography),
            typeof(FontTypography), typeof(TextBlock), new PropertyMetadata(FontTypography.Body));
    }
}
