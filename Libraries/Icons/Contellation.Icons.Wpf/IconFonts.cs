using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace Contellation.Icons
{
    /// <summary>
    /// Truy cập font biểu tượng đã nhúng trong assembly (FontFamily / Typeface theo <see cref="IconSet"/>).
    /// </summary>
    public static class IconFonts
    {
        private static readonly FontFamily?[] _families = new FontFamily?[6];
        private static readonly Typeface?[] _typefaces = new Typeface?[6];

        /// <summary>
        /// <c>true</c>: ném lỗi khi tên biểu tượng không hợp lệ (hữu ích khi phát triển). Mặc định <c>false</c>:
        /// ghi cảnh báo vào Trace/Output và không vẽ gì, tránh làm sập giao diện vì dữ liệu sai.
        /// </summary>
        public static bool ThrowOnUnknownIcon { get; set; }

        // Truy cập Application để WPF đăng ký sẵn scheme "pack://" (kể cả khi chạy ở chế độ thiết kế).
        private static Uri PackBaseUri
        {
            get
            {
                _ = Application.Current;
                return new Uri("pack://application:,,,/");
            }
        }

        /// <summary>FontFamily của bộ biểu tượng (dùng cho TextBlock.FontFamily).</summary>
        public static FontFamily GetFontFamily(IconSet set)
        {
            var index = (int)set;
            var family = _families[index];
            if (family != null)
            {
                return family;
            }

            var info = IconFontInfo.For(set);
            var assembly = typeof(IconFonts).Assembly.GetName().Name;
            family = new FontFamily(PackBaseUri, $"./{assembly};component/Fonts/#{info.FamilyName}");
            _families[index] = family;
            return family;
        }

        /// <summary>Typeface của bộ biểu tượng.</summary>
        public static Typeface GetTypeface(IconSet set)
        {
            var index = (int)set;
            var typeface = _typefaces[index];
            if (typeface == null)
            {
                typeface = new Typeface(GetFontFamily(set), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
                _typefaces[index] = typeface;
            }

            return typeface;
        }

        /// <summary>Chuyển giá trị bất kỳ (IconGlyph, chuỗi "fa:Star", enum biểu tượng) thành <see cref="IconGlyph"/>.</summary>
        public static IconGlyph ToGlyph(object? value)
        {
            switch (value)
            {
                case null:
                    return IconGlyph.Empty;
                case IconGlyph glyph:
                    return glyph;
                case FontAwesomeIcon fa:
                    return fa;
                case MaterialDesignIcon md:
                    return md;
                case FluentRegularIcon fr:
                    return fr;
                case FluentFilledIcon ff:
                    return ff;
                case string text:
                    if (IconGlyph.TryParse(text, out var parsed))
                    {
                        return parsed;
                    }

                    var message = $"Không tìm thấy biểu tượng '{text}' (dùng dạng 'fa:Star', 'mdi:Account', 'fluent:Home24'...).";
                    if (ThrowOnUnknownIcon)
                    {
                        throw new FormatException(message);
                    }

                    Trace.TraceWarning("Contellation.Icons: " + message);
                    return IconGlyph.Empty;
                default:
                    throw new ArgumentException($"Kiểu '{value.GetType()}' không phải biểu tượng hợp lệ.", nameof(value));
            }
        }
    }
}
