using Contellation.Icons;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Contellation.Custom.Converters.Controls
{
    /// <summary>
    /// Chuyển giá trị biểu tượng thành nội dung mà <see cref="System.Windows.Controls.ContentPresenter"/> hiển thị được.
    /// Dùng trong template của <c>TitleBar</c> (khoá tài nguyên <c>IconContentConverter</c>).
    /// </summary>
    /// <remarks>
    /// <para>Quy tắc chuyển:</para>
    /// <list type="bullet">
    /// <item><see langword="null"/> hoặc chuỗi trắng → <see langword="null"/>.</item>
    /// <item><see cref="Icon"/>, <see cref="ImageSource"/> hoặc <see cref="UIElement"/> → giữ nguyên.</item>
    /// <item><see cref="IconGlyph"/> (không rỗng), enum biểu tượng, hoặc chuỗi Kind (<c>fa:House</c>, <c>mdi:Account</c>...)
    /// → control <see cref="Icon"/>.</item>
    /// <item>Chuỗi là đường dẫn/URI ảnh hợp lệ → <see cref="BitmapImage"/>.</item>
    /// <item>Các giá trị khác → trả nguyên để trình bày như nội dung thường.</item>
    /// </list>
    /// Không chuyển ngược (<see cref="ConvertBack"/> không được hỗ trợ).
    /// </remarks>
    public class IconContentConverter : IValueConverter
    {
        /// <summary>Thể hiện dùng chung, có thể gọi từ mã nếu không lấy converter trong tài nguyên XAML.</summary>
        public static readonly IconContentConverter Instance = new IconContentConverter();

        /// <summary>Chuyển giá trị nguồn thành nội dung hiển thị được.</summary>
        /// <param name="value">Kind, enum, <see cref="IconGlyph"/>, ảnh, phần tử giao diện, hoặc <see langword="null"/>.</param>
        /// <param name="targetType">Kiểu đích (thường là <see cref="object"/>).</param>
        /// <param name="parameter">Không dùng.</param>
        /// <param name="culture">Không dùng.</param>
        /// <returns>Control <see cref="Icon"/>, <see cref="ImageSource"/>, <see cref="UIElement"/>, hoặc <see langword="null"/>.</returns>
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

        /// <summary>Không hỗ trợ chuyển ngược.</summary>
        /// <param name="value">Bị bỏ qua.</param>
        /// <param name="targetType">Bị bỏ qua.</param>
        /// <param name="parameter">Bị bỏ qua.</param>
        /// <param name="culture">Bị bỏ qua.</param>
        /// <returns>Không bao giờ trả về; luôn ném <see cref="NotSupportedException"/>.</returns>
        /// <exception cref="NotSupportedException">Luôn được ném.</exception>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
