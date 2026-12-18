using System.Globalization;
using System.Windows.Data;

namespace Contellation.Custom.Converters.Controls
{
    /// <summary>
    /// Thêm mới: CardExpander.xaml dùng {StaticResource AnimationFactorToValueConverter} nhưng thư viện chưa có converter/khoá này
    /// → lỗi "Cannot find resource" khi template được nạp. Nhân chiều cao nội dung (values[0]) với hệ số animation (values[1], đặt qua Tag);
    /// ConverterParameter="negative" → đảo dấu (trượt lên).
    /// </summary>
    internal sealed class AnimationFactorToValueConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2 || values[0] is not double complete) return 0.0;
            double factor = values[1] switch
            {
                double d => d,
                string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var p) => p,
                _ => 0.0
            };
            if (parameter is string str && str == "negative") factor = -factor;
            return factor * complete;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
