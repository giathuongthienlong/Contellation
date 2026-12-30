// Thêm mới: Bộ chuyển đổi kiểm tra bản ghi có thuộc công ty đang làm việc hay thuộc công ty con (chỉ xem) để ẩn nút sửa/xóa/duyệt trên WPF.
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Systems.ViewModels.Converters
{
    /// <summary>
    /// So sánh <c>CompanyId</c> của dòng dữ liệu với <c>ActiveCompanyId</c> của phiên làm việc hiện tại.
    /// Trả <see cref="Visibility.Visible"/> nếu được phép ghi (cùng công ty và có quyền); với tham số <c>Invert</c> trả <see cref="Visibility.Visible"/> khi là dữ liệu công ty con (chỉ xem).
    /// </summary>
    public sealed class HrmCompanyWritableConverter : IMultiValueConverter
    {
        /// <inheritdoc />
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            string? rowCompanyId = values.Length > 0 ? values[0]?.ToString()?.Trim() : null;
            string? activeCompanyId = values.Length > 1 ? values[1]?.ToString()?.Trim() : null;
            bool hasPermission = values.Length <= 2 || values[2] is not bool b || b;

            bool isSameCompany = string.IsNullOrWhiteSpace(rowCompanyId)
                                 || string.IsNullOrWhiteSpace(activeCompanyId)
                                 || string.Equals(rowCompanyId, activeCompanyId, StringComparison.OrdinalIgnoreCase);

            bool invert = string.Equals(parameter?.ToString(), "Invert", StringComparison.OrdinalIgnoreCase);
            if (invert)
                return !isSameCompany ? Visibility.Visible : Visibility.Collapsed;

            return isSameCompany && hasPermission ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <inheritdoc />
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
