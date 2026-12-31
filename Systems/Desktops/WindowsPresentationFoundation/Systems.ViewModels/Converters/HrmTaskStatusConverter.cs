// Thêm mới: Bộ chuyển đổi hiển thị trạng thái công việc bằng tiếng Việt trên giao diện.
using System.Globalization;
using System.Windows.Data;
using Systems.ViewModels.Services;

namespace Systems.ViewModels.Converters
{
    /// <summary>Chuyển mã trạng thái công việc thành chữ tiếng Việt để hiển thị.</summary>
    public sealed class HrmTaskStatusConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => HrmTaskStatusText.Get(value as string);

        /// <inheritdoc />
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
