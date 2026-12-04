using Contellation.Genaral.Enums.QRCoder;
using Contellation.General.Extensions.QRCoder;

namespace Contellation.Genaral.QRCoder
{
    /// <summary>
    /// Tạo mã QR dạng PNG hoặc SVG theo cách đơn giản, không dùng GDI+ (<c>System.Drawing</c>).
    /// Dùng được trên Windows, Linux, macOS, web (ASP.NET) và mobile.
    /// </summary>
    /// <remarks>
    /// <para>- PNG được tạo bằng <see cref="PngByteQRCode"/>, SVG bằng <see cref="SvgQRCode"/>. Hai bộ vẽ này tự ghi byte, không gọi GDI+.</para>
    /// <para>- Màu truyền bằng chuỗi HEX (<c>#RGB</c>, <c>#RRGGBB</c> hoặc <c>#RRGGBBAA</c>). Để trống thì dùng đen trên nền trắng.</para>
    /// <para>- Với chuỗi, mức sửa lỗi mặc định là <see cref="ECCLevel.Q"/>. Với <see cref="Payload"/>, mặc định <see cref="ECCLevel.Default"/> để giữ mức sửa lỗi mà payload yêu cầu (payload không đặt thì là M).</para>
    /// <para>- Mỗi lần gọi tự tạo và giải phóng <see cref="QRCodeData"/>. Không cần <c>using</c> phía nơi gọi.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// byte[] png = QRCodeHelper.ToPng("https://example.com");
    /// string dataUri = QRCodeHelper.ToDataUri("https://example.com");
    /// string svg = QRCodeHelper.ToSvg("https://example.com");
    /// </code>
    /// </example>
    public static class QRCodeHelper
    {
        /// <summary> Số pixel mặc định cho mỗi ô (module) của mã QR. </summary>
        public const int DefaultPixelsPerModule = 20;

        /// <summary>
        /// Tạo mã QR dạng PNG từ một chuỗi.
        /// </summary>
        /// <param name="_text"> Nội dung mã QR. </param>
        /// <param name="_pixelsPerModule"> Số pixel mỗi ô. Mặc định 20. </param>
        /// <param name="_ecc"> Mức sửa lỗi. Mặc định <see cref="ECCLevel.Q"/>. </param>
        /// <param name="_darkColorHex"> Màu ô tối, dạng HEX. Null thì dùng đen. </param>
        /// <param name="_lightColorHex"> Màu ô sáng / nền, dạng HEX. Null thì dùng trắng. </param>
        /// <param name="_drawQuietZones"> True thì vẽ viền trắng quanh mã. </param>
        /// <returns> Nội dung file PNG. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_text"/> là null. </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="_pixelsPerModule"/> nhỏ hơn 1. </exception>
        public static byte[] ToPng(
            string _text,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
        {
            ArgumentNullException.ThrowIfNull(_text);
            using var data = QRCodeGenerator.GenerateQrCode(_text, _ecc);
            return RenderPng(data, _pixelsPerModule, _darkColorHex, _lightColorHex, _drawQuietZones);
        }

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload (WiFi, URL, OTP, ...).
        /// </summary>
        /// <param name="_payload"> Payload đã dựng sẵn, ví dụ <c>new WiFi(...)</c>. </param>
        /// <param name="_pixelsPerModule"> Số pixel mỗi ô. Mặc định 20. </param>
        /// <param name="_ecc"> Mức sửa lỗi. Mặc định <see cref="ECCLevel.Default"/>: dùng mức của payload. </param>
        /// <param name="_darkColorHex"> Màu ô tối, dạng HEX. Null thì dùng đen. </param>
        /// <param name="_lightColorHex"> Màu ô sáng / nền, dạng HEX. Null thì dùng trắng. </param>
        /// <param name="_drawQuietZones"> True thì vẽ viền trắng quanh mã. </param>
        /// <returns> Nội dung file PNG. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_payload"/> là null. </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="_pixelsPerModule"/> nhỏ hơn 1, hoặc mức sửa lỗi xung đột với payload. </exception>
        public static byte[] ToPng(
            Payload _payload,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
        {
            ArgumentNullException.ThrowIfNull(_payload);
            using var data = CreatePayloadData(_payload, _ecc);
            return RenderPng(data, _pixelsPerModule, _darkColorHex, _lightColorHex, _drawQuietZones);
        }

        /// <summary>
        /// Tạo mã QR dạng PNG từ một chuỗi và trả về chuỗi Base64 (không có tiền tố data URI).
        /// </summary>
        public static string ToPngBase64(
            string _text,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => Convert.ToBase64String(ToPng(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones));

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload và trả về chuỗi Base64 (không có tiền tố data URI).
        /// </summary>
        public static string ToPngBase64(
            Payload _payload,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => Convert.ToBase64String(ToPng(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones));

        /// <summary>
        /// Tạo mã QR dạng PNG từ một chuỗi và trả về data URI dùng được trong <c>img src</c> hoặc CSS:
        /// <c>data:image/png;base64,...</c>.
        /// </summary>
        public static string ToDataUri(
            string _text,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => "data:image/png;base64," + ToPngBase64(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload và trả về data URI <c>data:image/png;base64,...</c>.
        /// </summary>
        public static string ToDataUri(
            Payload _payload,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => "data:image/png;base64," + ToPngBase64(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <summary>
        /// Tạo mã QR dạng SVG (chuỗi XML) từ một chuỗi.
        /// </summary>
        /// <param name="_text"> Nội dung mã QR. </param>
        /// <param name="_pixelsPerModule"> Số pixel mỗi ô, dùng cho thuộc tính width/height của SVG. Mặc định 20. </param>
        /// <param name="_ecc"> Mức sửa lỗi. Mặc định <see cref="ECCLevel.Q"/>. </param>
        /// <param name="_darkColorHex"> Màu ô tối, dạng HEX. Null thì dùng đen. </param>
        /// <param name="_lightColorHex"> Màu ô sáng / nền, dạng HEX. Null thì dùng trắng. </param>
        /// <param name="_drawQuietZones"> True thì vẽ viền quanh mã. </param>
        /// <returns> Chuỗi SVG. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_text"/> là null. </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="_pixelsPerModule"/> nhỏ hơn 1. </exception>
        public static string ToSvg(
            string _text,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
        {
            ArgumentNullException.ThrowIfNull(_text);
            using var data = QRCodeGenerator.GenerateQrCode(_text, _ecc);
            return RenderSvg(data, _pixelsPerModule, _darkColorHex, _lightColorHex, _drawQuietZones);
        }

        /// <summary>
        /// Tạo mã QR dạng SVG (chuỗi XML) từ một payload (WiFi, URL, OTP, ...).
        /// </summary>
        /// <param name="_payload"> Payload đã dựng sẵn. </param>
        /// <param name="_pixelsPerModule"> Số pixel mỗi ô. Mặc định 20. </param>
        /// <param name="_ecc"> Mức sửa lỗi. Mặc định <see cref="ECCLevel.Default"/>: dùng mức của payload. </param>
        /// <param name="_darkColorHex"> Màu ô tối, dạng HEX. Null thì dùng đen. </param>
        /// <param name="_lightColorHex"> Màu ô sáng / nền, dạng HEX. Null thì dùng trắng. </param>
        /// <param name="_drawQuietZones"> True thì vẽ viền quanh mã. </param>
        /// <returns> Chuỗi SVG. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_payload"/> là null. </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="_pixelsPerModule"/> nhỏ hơn 1, hoặc mức sửa lỗi xung đột với payload. </exception>
        public static string ToSvg(
            Payload _payload,
            int _pixelsPerModule = DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
        {
            ArgumentNullException.ThrowIfNull(_payload);
            using var data = CreatePayloadData(_payload, _ecc);
            return RenderSvg(data, _pixelsPerModule, _darkColorHex, _lightColorHex, _drawQuietZones);
        }

        private static QRCodeData CreatePayloadData(Payload payload, ECCLevel ecc)
            => ecc == ECCLevel.Default
                ? QRCodeGenerator.GenerateQrCode(payload)
                : QRCodeGenerator.GenerateQrCode(payload, ecc);

        private static byte[] RenderPng(QRCodeData data, int pixelsPerModule, string? darkColorHex, string? lightColorHex, bool drawQuietZones)
        {
            ValidatePixelsPerModule(pixelsPerModule);
            using var png = new PngByteQRCode(data);
            if (darkColorHex is null && lightColorHex is null)
                return png.GetGraphic(pixelsPerModule, drawQuietZones);

            return png.GetGraphic(
                pixelsPerModule,
                ParseHexColor(darkColorHex ?? "#000000", nameof(darkColorHex)),
                ParseHexColor(lightColorHex ?? "#FFFFFF", nameof(lightColorHex)),
                drawQuietZones);
        }

        private static string RenderSvg(QRCodeData data, int pixelsPerModule, string? darkColorHex, string? lightColorHex, bool drawQuietZones)
        {
            ValidatePixelsPerModule(pixelsPerModule);
            using var svg = new SvgQRCode(data);
            var dark = NormalizeHex(darkColorHex ?? "#000000", nameof(darkColorHex));
            var light = NormalizeHex(lightColorHex ?? "#FFFFFF", nameof(lightColorHex));
            return svg.GetGraphic(pixelsPerModule, dark, light, drawQuietZones);
        }

        private static void ValidatePixelsPerModule(int pixelsPerModule)
        {
            if (pixelsPerModule < 1)
                throw new ArgumentOutOfRangeException(nameof(pixelsPerModule), pixelsPerModule, "Số pixel mỗi ô phải lớn hơn hoặc bằng 1.");
        }

        private static byte[] ParseHexColor(string hex, string paramName)
        {
            var normalized = NormalizeHex(hex, paramName);
            return normalized.HexColorToByteArray();
        }

        /// <summary>
        /// Kiểm tra chuỗi màu HEX và trả về dạng có dấu # ở đầu.
        /// </summary>
        private static string NormalizeHex(string hex, string paramName)
        {
            if (string.IsNullOrWhiteSpace(hex))
                throw new ArgumentException("Màu HEX không được để trống.", paramName);

            var value = hex.Trim();
            var digits = value.StartsWith('#') ? value[1..] : value;
            if (digits.Length is not (3 or 6 or 8) || !IsHex(digits))
                throw new ArgumentException("Màu phải là HEX dạng #RGB, #RRGGBB hoặc #RRGGBBAA.", paramName);

            if (digits.Length == 3)
            {
                digits = string.Concat(digits[0], digits[0], digits[1], digits[1], digits[2], digits[2]);
            }

            return "#" + digits;
        }

        private static bool IsHex(string digits)
        {
            foreach (var c in digits)
            {
                var isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!isHex)
                    return false;
            }
            return true;
        }
    }
}
