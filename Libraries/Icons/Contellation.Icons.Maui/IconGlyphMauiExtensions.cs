using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Contellation.Icons
{
    /// <summary>Dùng <see cref="IconGlyph"/> với các control MAUI (cần gọi <c>UseContellationIcons()</c> trước).</summary>
    public static class IconGlyphMauiExtensions
    {
        public const double DefaultSize = 24;

        /// <summary>Tên (bí danh) font để gán vào <c>FontFamily</c> của Label/Button...</summary>
        public static string GetFontFamily(this IconGlyph glyph) => IconFontInfo.For(glyph.Set).Alias;

        /// <summary>
        /// Biểu tượng dạng <see cref="ImageSource"/> (Image.Source, Button.ImageSource, ToolbarItem.IconImageSource, Tab icon...).
        /// </summary>
        public static FontImageSource ToImageSource(this IconGlyph glyph, Color? color = null, double size = DefaultSize)
        {
            var source = new FontImageSource
            {
                FontFamily = glyph.GetFontFamily(),
                Glyph = glyph.Text,
                Size = size,
            };
            if (color != null)
            {
                source.Color = color;
            }

            return source;
        }
    }
}
