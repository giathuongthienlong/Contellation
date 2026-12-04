using Contellation.Genaral.Enums.QRCoder;
using Contellation.Genaral.QRCoder;

namespace Contellation.General.Interfaces.QRCoder
{
    /// <summary>
    /// Tạo mã QR dạng PNG hoặc SVG, không dùng GDI+.
    /// Dùng được trên Windows, Linux, web và mobile.
    /// </summary>
    /// <remarks>
    /// <para>- Cài đặt: <see cref="QRCodeHelper"/> (static) hoặc <see cref="QRCodeService"/> (tiêm qua DI).</para>
    /// <para>- Màu truyền bằng chuỗi HEX. Để trống thì dùng đen trên nền trắng.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// In_QRCode qr = new QRCodeService();
    /// byte[] png = qr.ToPng("https://example.com");
    /// </code>
    /// </example>
    public interface In_QRCode
    {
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
        byte[] ToPng(
            string _text,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload (WiFi, URL, OTP, ...).
        /// </summary>
        /// <param name="_payload"> Payload đã dựng sẵn. </param>
        /// <param name="_pixelsPerModule"> Số pixel mỗi ô. Mặc định 20. </param>
        /// <param name="_ecc"> Mức sửa lỗi. Mặc định <see cref="ECCLevel.Default"/>: dùng mức của payload. </param>
        /// <param name="_darkColorHex"> Màu ô tối, dạng HEX. Null thì dùng đen. </param>
        /// <param name="_lightColorHex"> Màu ô sáng / nền, dạng HEX. Null thì dùng trắng. </param>
        /// <param name="_drawQuietZones"> True thì vẽ viền trắng quanh mã. </param>
        /// <returns> Nội dung file PNG. </returns>
        byte[] ToPng(
            Payload _payload,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một chuỗi và trả về chuỗi Base64.
        /// </summary>
        string ToPngBase64(
            string _text,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload và trả về chuỗi Base64.
        /// </summary>
        string ToPngBase64(
            Payload _payload,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một chuỗi và trả về data URI <c>data:image/png;base64,...</c> dùng cho <c>img src</c>.
        /// </summary>
        string ToDataUri(
            string _text,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng PNG từ một payload và trả về data URI <c>data:image/png;base64,...</c>.
        /// </summary>
        string ToDataUri(
            Payload _payload,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng SVG từ một chuỗi.
        /// </summary>
        string ToSvg(
            string _text,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);

        /// <summary>
        /// Tạo mã QR dạng SVG từ một payload.
        /// </summary>
        string ToSvg(
            Payload _payload,
            int _pixelsPerModule = 20,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true);
    }
}
