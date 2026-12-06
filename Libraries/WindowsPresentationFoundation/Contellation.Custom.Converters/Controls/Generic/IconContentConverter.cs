using Contellation.Icons;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Contellation.Custom.Converters.Controls
{
    /// <summary>
    /// Đưa giá trị Icon về nội dung hiển thị được: ImageSource/UIElement giữ nguyên;
    /// chuỗi Kind, enum biểu tượng hoặc <see cref="IconGlyph"/> thành control <see cref="Icon"/>.
    /// </summary>
    public class IconContentConverter : IValueConverter
    {
        public static readonly IconContentConverter Instance = new IconContentConverter();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is null)
            {
                return null;
            }

            if (value is Icon or ImageSource or UIElement)
            {
                return value;
            }

            if (value is IconGlyph glyph)
            {
                return glyph.IsEmpty ? null : new Icon { Kind = glyph };
            }

            if (value is Enum)
            {
                return new Icon { Kind = value };
            }

            if (value is string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return null;
                }

                if (IconGlyph.TryParse(text, out var parsed) && !parsed.IsEmpty)
                {
                    return new Icon { Kind = text };
                }

                if (Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var uri))
                {
                    try
                    {
                        return new BitmapImage(uri);
                    }
                    catch
                    {
                        // Không phải đường dẫn ảnh — trả nguyên giá trị để ContentPresenter hiện chữ.
                    }
                }

                return value;
            }

            return value;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
