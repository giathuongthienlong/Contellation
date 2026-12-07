using System.Globalization;
using System.Windows.Data;

namespace Contellation.Custom.Converters.Controls
{
    /// <summary>
    /// Converter đổi biểu tượng nút hiện/ẩn mật khẩu: trả về chuỗi Kind của Contellation.Icons
    /// (dùng cho <c>icons:Icon.Kind</c>), không còn dùng emoji.
    /// </summary>
    public class RevealIconConverter : IValueConverter
    {
        /// <summary>Kind khi mật khẩu đang được hiện (bấm để ẩn lại).</summary>
        public const string HideKind = "fa:EyeSlash";

        /// <summary>Kind khi mật khẩu đang bị che (bấm để hiện).</summary>
        public const string ShowKind = "fa:Eye";

        /// <summary>Thể hiện dùng chung.</summary>
        public static readonly RevealIconConverter Instance = new RevealIconConverter();

        /// <summary>
        /// <see langword="true"/> (đang hiện mật khẩu) → <c>fa:EyeSlash</c>;
        /// <see langword="false"/> hoặc giá trị khác → <c>fa:Eye</c>.
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is true ? HideKind : ShowKind;
        }

        /// <summary>Không hỗ trợ chuyển ngược.</summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
