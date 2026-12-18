using System.Windows;
using System.Windows.Media;

namespace Contellation.Icons
{
    /// <summary>
    /// Vẽ biểu tượng ra <see cref="ImageSource"/> (cho Image, MenuItem.Icon, cửa sổ, khay hệ thống...) hoặc
    /// <see cref="Geometry"/> (cho Path). Ô vẽ luôn là hình vuông <c>size × size</c>, biểu tượng canh giữa.
    /// </summary>
    public static class IconRenderer
    {
        public const double DefaultSize = 16;

        /// <summary>Vẽ biểu tượng thành ảnh vector (đã Freeze). Trả về <c>null</c> nếu font không có ký tự.</summary>
        public static ImageSource? ToImageSource(this IconGlyph glyph, Brush? foreground = null, double size = DefaultSize)
        {
            if (!TryGetGlyph(glyph, out var typeface, out var index, size, out var origin))
            {
                return null;
            }

            typeface.TryGetGlyphTypeface(out var glyphTypeface);
            var advance = glyphTypeface!.AdvanceWidths[index] * size;
            var run = new GlyphRun(
                glyphTypeface,
                0,
                false,
                size,
                1.0f,
                new[] { index },
                origin,
                new[] { advance },
                null,
                null,
                null,
                null,
                null,
                null);

            var brush = foreground ?? SystemColors.ControlTextBrush;
            if (brush.CanFreeze)
            {
                brush = brush.Clone();
                brush.Freeze();
            }

            var group = new DrawingGroup();
            // Nền trong suốt giữ ô vuông size × size để mọi biểu tượng cùng kích thước.
            group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, size, size))));
            group.Children.Add(new GlyphRunDrawing(brush, run));
            group.Freeze();
            var image = new DrawingImage(group);
            image.Freeze();
            return image;
        }

        /// <summary>Đường viền của biểu tượng dạng <see cref="Geometry"/> (đã Freeze). <c>null</c> nếu không có ký tự.</summary>
        public static Geometry? ToGeometry(this IconGlyph glyph, double size = DefaultSize)
        {
            if (!TryGetGlyph(glyph, out var typeface, out var index, size, out var origin))
            {
                return null;
            }

            typeface.TryGetGlyphTypeface(out var glyphTypeface);
            var outline = glyphTypeface!.GetGlyphOutline(index, size, size);
            var geometry = new GeometryGroup { FillRule = FillRule.Nonzero };
            geometry.Children.Add(outline);
            geometry.Transform = new TranslateTransform(origin.X, origin.Y);
            geometry.Freeze();
            return geometry;
        }

        private static bool TryGetGlyph(IconGlyph glyph, out Typeface typeface, out ushort index, double size, out Point origin)
        {
            typeface = default!;
            index = 0;
            origin = default;
            if (glyph.IsEmpty)
            {
                return false;
            }

            typeface = IconFonts.GetTypeface(glyph.Set);
            if (!typeface.TryGetGlyphTypeface(out var glyphTypeface)
                || !glyphTypeface.CharacterToGlyphMap.TryGetValue(glyph.CodePoint, out index))
            {
                return false;
            }

            // Canh giữa ngang theo độ rộng ký tự, dọc theo chiều cao dòng của font.
            var advance = glyphTypeface.AdvanceWidths[index] * size;
            var x = (size - advance) / 2;
            var y = ((size - glyphTypeface.Height * size) / 2) + (glyphTypeface.Baseline * size);
            origin = new Point(x, y);
            return true;
        }
    }
}
