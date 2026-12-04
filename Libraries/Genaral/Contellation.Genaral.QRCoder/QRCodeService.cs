using Contellation.Genaral.Enums.QRCoder;
using Contellation.General.Interfaces.QRCoder;

namespace Contellation.Genaral.QRCoder
{
    /// <summary>
    /// Cài đặt <see cref="In_QRCode"/>: chuyển tiếp sang <see cref="QRCodeHelper"/>.
    /// Dùng khi muốn tiêm dịch vụ tạo mã QR qua DI.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddSingleton&lt;In_QRCode, QRCodeService&gt;();
    /// </code>
    /// </example>
    public sealed class QRCodeService : In_QRCode
    {
        /// <inheritdoc />
        public byte[] ToPng(
            string _text,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToPng(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public byte[] ToPng(
            Payload _payload,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToPng(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToPngBase64(
            string _text,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToPngBase64(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToPngBase64(
            Payload _payload,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToPngBase64(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToDataUri(
            string _text,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToDataUri(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToDataUri(
            Payload _payload,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToDataUri(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToSvg(
            string _text,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Q,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToSvg(_text, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);

        /// <inheritdoc />
        public string ToSvg(
            Payload _payload,
            int _pixelsPerModule = QRCodeHelper.DefaultPixelsPerModule,
            ECCLevel _ecc = ECCLevel.Default,
            string? _darkColorHex = null,
            string? _lightColorHex = null,
            bool _drawQuietZones = true)
            => QRCodeHelper.ToSvg(_payload, _pixelsPerModule, _ecc, _darkColorHex, _lightColorHex, _drawQuietZones);
    }
}
