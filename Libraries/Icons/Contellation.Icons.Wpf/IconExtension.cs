using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace Contellation.Icons
{
    /// <summary>
    /// Markup extension một cho tất cả: tự trả về đúng kiểu theo thuộc tính đích.
    /// <code>
    /// &lt;Button Content="{icons:Icon fa:Floppy-Disk}"/&gt;                         → Icon (control)
    /// &lt;Image Source="{icons:Icon mdi:Account, Size=32, Foreground=Orange}"/&gt;  → ImageSource
    /// &lt;Path Data="{icons:Icon fluent:Home24, Size=20}" Fill="Black"/&gt;          → Geometry
    /// &lt;TextBlock Text="{icons:Icon fa:Star}" FontFamily="{icons:Icon fa:Star}"/&gt; → chuỗi ký tự / FontFamily
    /// </code>
    /// </summary>
    [MarkupExtensionReturnType(typeof(object))]
    public class IconExtension : MarkupExtension
    {
        public IconExtension()
        {
        }

        public IconExtension(object kind)
        {
            Kind = kind;
        }

        /// <summary>Chuỗi ("fa:Star"), <see cref="IconGlyph"/> hoặc enum biểu tượng.</summary>
        [ConstructorArgument("kind")]
        public object? Kind { get; set; }

        /// <summary>Kích thước (px). Bỏ trống: Icon theo FontSize, ảnh/hình dùng 16.</summary>
        public double Size { get; set; } = double.NaN;

        public Brush? Foreground { get; set; }

        public bool Spin { get; set; }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var glyph = IconFonts.ToGlyph(Kind);
            var target = serviceProvider.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
            var type = (target?.TargetProperty as DependencyProperty)?.PropertyType
                       ?? (target?.TargetProperty as PropertyInfo)?.PropertyType;
            var size = double.IsNaN(Size) ? IconRenderer.DefaultSize : Size;

            if (type == typeof(string))
            {
                return glyph.Text;
            }

            if (type == typeof(FontFamily))
            {
                return IconFonts.GetFontFamily(glyph.Set);
            }

            if (type != null && typeof(ImageSource).IsAssignableFrom(type))
            {
                return glyph.ToImageSource(Foreground, size)!;
            }

            if (type != null && typeof(Geometry).IsAssignableFrom(type))
            {
                return glyph.ToGeometry(size)!;
            }

            var icon = new Icon { Kind = glyph, Size = Size, Spin = Spin };
            if (Foreground != null)
            {
                icon.Foreground = Foreground;
            }

            return icon;
        }
    }
}
