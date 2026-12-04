using Contellation.Custom.Interfaces.Control.Number;
using System.Globalization;

// Giữ namespace cũ để code WPF hiện có (NumberBox) tiếp tục biên dịch sau khi chuyển sang Core.
namespace Contellation.Custom.Controls.Boxs.Number
{
    /// <summary>
    /// Bộ định dạng/đọc số mặc định: định dạng "G" theo <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    public class ValidateNumberFormatter : INumberFormatter, INumberParser
    {
        /// <inheritdoc />
        public string FormatDouble(double? value)
        {
            return value?.ToString(GetFormatSpecifier(), GetCurrentCultureConverter()) ?? string.Empty;
        }

        /// <inheritdoc />
        public string FormatInt(int? value)
        {
            return value?.ToString(GetFormatSpecifier(), GetCurrentCultureConverter()) ?? string.Empty;
        }

        /// <inheritdoc />
        public string FormatUInt(uint? value)
        {
            return value?.ToString(GetFormatSpecifier(), GetCurrentCultureConverter()) ?? string.Empty;
        }

        /// <inheritdoc />
        public double? ParseDouble(string? value) { return double.TryParse(value, out double d) ? d : null; }

        /// <inheritdoc />
        public int? ParseInt(string? value) { return int.TryParse(value, out int i) ? i : null; }

        /// <inheritdoc />
        public uint? ParseUInt(string? value) { return uint.TryParse(value, out uint ui) ? ui : (uint?)null; }

        private static string GetFormatSpecifier() { return "G"; }

        private static CultureInfo GetCurrentCultureConverter() { return CultureInfo.CurrentCulture; }
    }
}
