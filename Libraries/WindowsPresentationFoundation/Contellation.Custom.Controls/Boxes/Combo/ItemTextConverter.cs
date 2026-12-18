using System.Globalization;
using System.Windows.Data;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Converter lấy chữ hiển thị của một mục theo đường dẫn thuộc tính (DisplayMemberPath).
    /// Giá trị vào: [0] = mục, [1] = đường dẫn (chuỗi, có thể rỗng). Dùng cho chip của <see cref="CheckComboBox"/>.
    /// </summary>
    public sealed class ItemTextConverter : IMultiValueConverter
    {
        /// <summary>Thể hiện dùng chung.</summary>
        public static readonly ItemTextConverter Instance = new ItemTextConverter();

        /// <summary>Trả về chữ hiển thị của mục.</summary>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            object? item = values.Length > 0 ? values[0] : null;
            string? path = values.Length > 1 ? values[1] as string : null;
            return LoadMoreHelper.GetItemText(item, path);
        }

        /// <summary>Không hỗ trợ chuyển ngược.</summary>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
