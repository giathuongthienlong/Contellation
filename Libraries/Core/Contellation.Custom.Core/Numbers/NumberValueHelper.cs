using System;
using System.Globalization;

namespace Contellation.Custom.Core.Numbers
{
    /// <summary>
    /// Các phép tính giá trị dùng chung cho NumberBox trên mọi nền tảng:
    /// giới hạn Minimum/Maximum, làm tròn theo DecimalPlaces, bước tăng/giảm, định dạng và đọc chuỗi.
    /// </summary>
    public static class NumberValueHelper
    {
        /// <summary>
        /// Số chữ số thập phân tối đa được chấp nhận (giới hạn của <see cref="Math.Round(double, int)"/>).
        /// </summary>
        public const int MaxDecimalPlaces = 15;

        /// <summary>
        /// Giới hạn <paramref name="_value"/> trong khoảng [<paramref name="_minimum"/>, <paramref name="_maximum"/>].
        /// Nếu <paramref name="_minimum"/> lớn hơn <paramref name="_maximum"/> thì <paramref name="_maximum"/> được ưu tiên.
        /// </summary>
        public static double Clamp(double _value, double _minimum, double _maximum)
        {
            if (double.IsNaN(_value)) { return _value; }
            if (_value < _minimum) { _value = _minimum; }
            if (_value > _maximum) { _value = _maximum; }
            return _value;
        }

        /// <summary>
        /// Làm tròn <paramref name="_value"/> tới <paramref name="_decimalPlaces"/> chữ số thập phân
        /// (giới hạn 0..<see cref="MaxDecimalPlaces"/>, kiểu làm tròn <see cref="MidpointRounding.AwayFromZero"/>).
        /// </summary>
        public static double Round(double _value, int _decimalPlaces)
        {
            if (double.IsNaN(_value) || double.IsInfinity(_value)) { return _value; }
            return Math.Round(_value, NormalizeDecimalPlaces(_decimalPlaces), MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Chuẩn hoá giá trị: làm tròn rồi giới hạn Minimum/Maximum. <c>null</c> giữ nguyên <c>null</c>.
        /// </summary>
        public static double? Coerce(double? _value, double _minimum, double _maximum, int _decimalPlaces)
        {
            if (_value is null) { return null; }
            return Clamp(Round(_value.Value, _decimalPlaces), _minimum, _maximum);
        }

        /// <summary>
        /// Cộng <paramref name="_change"/> vào giá trị hiện tại (<c>null</c> coi như 0) rồi giới hạn Minimum/Maximum.
        /// </summary>
        public static double Step(double? _value, double _change, double _minimum, double _maximum)
        {
            return Clamp((_value ?? 0d) + _change, _minimum, _maximum);
        }

        /// <summary>
        /// Định dạng theo mẫu <c>N{DecimalPlaces}</c> (có dấu phân cách hàng nghìn) của văn hoá <paramref name="_provider"/>
        /// (mặc định <see cref="CultureInfo.CurrentCulture"/>). <c>null</c> → chuỗi rỗng.
        /// </summary>
        public static string Format(double? _value, int _decimalPlaces, IFormatProvider? _provider = null)
        {
            if (_value is null) { return string.Empty; }
            string format = "N" + NormalizeDecimalPlaces(_decimalPlaces).ToString(CultureInfo.InvariantCulture);
            return _value.Value.ToString(format, _provider ?? CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Đọc số từ chuỗi theo <see cref="NumberStyles.Any"/> và văn hoá <paramref name="_provider"/>
        /// (mặc định <see cref="CultureInfo.CurrentCulture"/>). Chuỗi rỗng/khoảng trắng trả về <c>false</c>.
        /// </summary>
        public static bool TryParse(string? _text, out double _value, IFormatProvider? _provider = null)
        {
            _value = 0d;
            if (string.IsNullOrWhiteSpace(_text)) { return false; }
            return double.TryParse(_text, NumberStyles.Any, _provider ?? CultureInfo.CurrentCulture, out _value)
                && !double.IsNaN(_value) && !double.IsInfinity(_value);
        }

        private static int NormalizeDecimalPlaces(int _decimalPlaces)
        {
            if (_decimalPlaces < 0) { return 0; }
            return _decimalPlaces > MaxDecimalPlaces ? MaxDecimalPlaces : _decimalPlaces;
        }
    }
}
