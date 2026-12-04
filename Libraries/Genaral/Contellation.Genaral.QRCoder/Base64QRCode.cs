#if !NETSTANDARD1_3
using System.Drawing;
using Color = System.Drawing.Color;

namespace Contellation.Genaral.QRCoder
{
    public class Base64QRCode : AbstractQRCode, IDisposable
    {
        public Base64QRCode() { }

        public Base64QRCode(QRCodeData data) : base(data) { }

        public string GetGraphic(int pixelsPerModule) => GetGraphic(pixelsPerModule, Color.Black, Color.White, true);

        public string GetGraphic(int pixelsPerModule, string darkColorHtmlHex, string lightColorHtmlHex, bool drawQuietZones = true, ImageType imgType = ImageType.Png)
            => GetGraphic(pixelsPerModule, ColorTranslator.FromHtml(darkColorHtmlHex), ColorTranslator.FromHtml(lightColorHtmlHex), drawQuietZones, imgType);

        public string GetGraphic(int pixelsPerModule, Color darkColor, Color lightColor, bool drawQuietZones = true, ImageType imgType = ImageType.Png)
        {
            if (imgType == ImageType.Png)
            {
                var pngCoder = new PngByteQRCode(QrCodeData);

                byte[] pngData;
                if (darkColor == Color.Black && lightColor == Color.White)
                {
                    pngData = pngCoder.GetGraphic(pixelsPerModule, drawQuietZones);
                }
                else
                {
                    byte[] darkColorBytes;
                    byte[] lightColorBytes;
                    if (darkColor.A != 255 || lightColor.A != 255)
                    {
                        darkColorBytes = new byte[] { darkColor.R, darkColor.G, darkColor.B, darkColor.A };
                        lightColorBytes = new byte[] { lightColor.R, lightColor.G, lightColor.B, lightColor.A };
                    }
                    else
                    {
                        darkColorBytes = new byte[] { darkColor.R, darkColor.G, darkColor.B };
                        lightColorBytes = new byte[] { lightColor.R, lightColor.G, lightColor.B };
                    }
                    pngData = pngCoder.GetGraphic(pixelsPerModule, darkColorBytes, lightColorBytes, drawQuietZones);
                }

                return Convert.ToBase64String(pngData, Base64FormattingOptions.None);
            }

#if SYSTEM_DRAWING
#pragma warning disable CA1416 // Validate platform compatibility
        var qr = new QRCode(QrCodeData);
        var base64 = string.Empty;
        using (var bmp = qr.GetGraphic(pixelsPerModule, darkColor, lightColor, drawQuietZones))
        {
            base64 = BitmapToBase64(bmp, imgType);
        }
        return base64;
#pragma warning restore CA1416 // Validate platform compatibility
#else
            throw new PlatformNotSupportedException("Only the PNG image type is supported on this platform.");
#endif
        }

#if SYSTEM_DRAWING
#if NET6_0_OR_GREATER
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
    public string GetGraphic(int pixelsPerModule, Color darkColor, Color lightColor, Bitmap icon, int iconSizePercent = 15, int iconBorderWidth = 6, bool drawQuietZones = true, ImageType imgType = ImageType.Png)
    {
        var qr = new QRCode(QrCodeData);
        var base64 = string.Empty;
        using (var bmp = qr.GetGraphic(pixelsPerModule, darkColor, lightColor, icon, iconSizePercent, iconBorderWidth, drawQuietZones))
        {
            base64 = BitmapToBase64(bmp, imgType);
        }
        return base64;
    }
#endif

#if SYSTEM_DRAWING
#if NET6_0_OR_GREATER
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
    private static string BitmapToBase64(Bitmap bmp, ImageType imgType)
    {
        var iFormat = imgType switch
        {
            ImageType.Png => ImageFormat.Png,
            ImageType.Jpeg => ImageFormat.Jpeg,
            ImageType.Gif => ImageFormat.Gif,
            _ => ImageFormat.Png,
        };
        using var memoryStream = new MemoryStream();
        bmp.Save(memoryStream, iFormat);
        return Convert.ToBase64String(memoryStream.ToArray(), Base64FormattingOptions.None);
    }
#endif

        public enum ImageType
        {
#if NET6_0_OR_GREATER
            [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
            Gif,
#if NET6_0_OR_GREATER
            [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
            Jpeg,
            Png
        }
    }
}

#endif