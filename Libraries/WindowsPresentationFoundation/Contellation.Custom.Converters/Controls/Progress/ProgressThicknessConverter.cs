using System.Globalization;
using System.Windows.Data;

namespace Contellation.Custom.Converters.Controls
{
    /// <summary>
    /// Đổi chiều cao của <c>ProgressRing</c> ra độ dày nét vòng (chiều cao / 8).
    /// </summary>
    /// <remarks>
    /// Thêm mới: ProgressRing.xaml tham chiếu converter này nhưng lớp chưa tồn tại (lỗi MC3074 khi build).
    /// </remarks>
    internal class ProgressThicknessConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is double height && !double.IsNaN(height) && height > 0)
            {
                return height / 8;
            }

            return 12d;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
