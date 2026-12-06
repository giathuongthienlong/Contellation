using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using Microsoft.Maui.Graphics;

[assembly: XmlnsDefinition("http://schemas.contellation.com/icons", "Contellation.Icons")]
[assembly: XmlnsDefinition("http://schemas.contellation.com/icons", "Contellation.Icons", AssemblyName = "Contellation.Icons.Core")]
[assembly: Microsoft.Maui.Controls.XmlnsPrefix("http://schemas.contellation.com/icons", "icons")]

namespace Contellation.Icons
{
    /// <summary>
    /// Markup extension cho MAUI XAML, trả về <see cref="ImageSource"/>:
    /// <code>
    /// &lt;Image Source="{icons:Icon fa:Star, Size=32, Color=Orange}"/&gt;
    /// &lt;Button ImageSource="{icons:Icon mdi:Account}"/&gt;
    /// </code>
    /// </summary>
    [ContentProperty(nameof(Kind))]
    public class IconExtension : IMarkupExtension<ImageSource>
    {
        /// <summary>Chuỗi ("fa:Star"), <see cref="IconGlyph"/> hoặc enum biểu tượng.</summary>
        public object? Kind { get; set; }

        public double Size { get; set; } = IconGlyphMauiExtensions.DefaultSize;

        public Color? Color { get; set; }

        public ImageSource ProvideValue(IServiceProvider serviceProvider)
        {
            var glyph = Kind switch
            {
                null => IconGlyph.Empty,
                IconGlyph g => g,
                FontAwesomeIcon fa => fa,
                MaterialDesignIcon md => md,
                FluentRegularIcon fr => fr,
                FluentFilledIcon ff => ff,
                string text => IconGlyph.Parse(text),
                _ => throw new ArgumentException($"Kiểu '{Kind.GetType()}' không phải biểu tượng hợp lệ."),
            };

            return glyph.ToImageSource(Color, Size);
        }

        object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
    }
}
