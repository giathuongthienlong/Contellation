using Contellation.General.Extensions.QRCoder;

namespace Contellation.Genaral.QRCoder
{
    public class BitmapByteQRCode : AbstractQRCode, IDisposable
    {
        private static readonly byte[] _bitmapHeaderPart1 = new byte[] { 0x42, 0x4D };
        private static readonly byte[] _bitmapHeaderPart2 = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x36, 0x00, 0x00, 0x00, 0x28, 0x00, 0x00, 0x00 };
        private static readonly byte[] _bitmapHeaderPartEnd = new byte[] { 0x01, 0x00, 0x18, 0x00 };

        public BitmapByteQRCode() { }

        public BitmapByteQRCode(QRCodeData data) : base(data) { }

        public byte[] GetGraphic(int pixelsPerModule) => GetGraphic(pixelsPerModule, new byte[] { 0x00, 0x00, 0x00 }, new byte[] { 0xFF, 0xFF, 0xFF });

        public byte[] GetGraphic(int pixelsPerModule, string darkColorHtmlHex, string lightColorHtmlHex) => GetGraphic(pixelsPerModule, darkColorHtmlHex.HexColorToByteArray(), lightColorHtmlHex.HexColorToByteArray());

        public byte[] GetGraphic(int pixelsPerModule, byte[] darkColorRgb, byte[] lightColorRgb)
        {
            var sideLength = QrCodeData.ModuleMatrix.Count * pixelsPerModule;

            // Pre-calculate color/module bytes
            byte[] moduleDark = new byte[pixelsPerModule * 3];
            byte[] moduleLight = new byte[pixelsPerModule * 3];
            for (int i = 0; i < pixelsPerModule * 3; i += 3)
            {
                moduleDark[i] = darkColorRgb[2];
                moduleDark[i + 1] = darkColorRgb[1];
                moduleDark[i + 2] = darkColorRgb[0];
                moduleLight[i] = lightColorRgb[2];
                moduleLight[i + 1] = lightColorRgb[1];
                moduleLight[i + 2] = lightColorRgb[0];
            }

            // Pre-calculate padding bytes
            var paddingLen = sideLength % 4;

            // Calculate filesize (header + pixel data + padding)
            var fileSize = 54 + (3 * (sideLength * sideLength)) + (sideLength * paddingLen);

            // Bitmap container
            byte[] bmp = new byte[fileSize];
            int ix = 0;

            // Header part 1
            Array.Copy(_bitmapHeaderPart1, 0, bmp, ix, _bitmapHeaderPart1.Length);
            ix += _bitmapHeaderPart1.Length;

            // Filesize
            CopyIntAs4ByteToArray(fileSize, ix, bmp);
            ix += 4;

            // Header part 2
            Array.Copy(_bitmapHeaderPart2, 0, bmp, ix, _bitmapHeaderPart2.Length);
            ix += _bitmapHeaderPart2.Length;

            // Width
            CopyIntAs4ByteToArray(sideLength, ix, bmp);
            ix += 4;
            // Height
            CopyIntAs4ByteToArray(sideLength, ix, bmp);
            ix += 4;

            // Header end
            Array.Copy(_bitmapHeaderPartEnd, 0, bmp, ix, _bitmapHeaderPartEnd.Length);
            ix += _bitmapHeaderPartEnd.Length;

            // Add header null-bytes
            ix += 24;


            // Draw qr code
            for (var x = sideLength - 1; x >= 0; x -= pixelsPerModule)
            {
                var modMatrixX = (x + pixelsPerModule) / pixelsPerModule - 1;

                // Write data for first pixel of pixelsPerModule
                int posStartFirstPx = ix;
                for (var y = 0; y < sideLength; y += pixelsPerModule)
                {
                    var module = QrCodeData.ModuleMatrix[modMatrixX][(y + pixelsPerModule) / pixelsPerModule - 1];
                    Array.Copy(module ? moduleDark : moduleLight, 0, bmp, ix, moduleDark.Length);
                    ix += moduleDark.Length;
                }
                // Add padding (to make line length a multiple of 4)
                ix += paddingLen;
                int lenFirstPx = ix - posStartFirstPx;

                // Re-write (copy) first pixel (pixelsPerModule - 1) times
                for (int pm = 0; pm < (pixelsPerModule - 1); pm++)
                {
                    // Draw pixels
                    Array.Copy(bmp, posStartFirstPx, bmp, ix, lenFirstPx);
                    ix += lenFirstPx;
                }
            }

            return bmp;
        }

        private static void CopyIntAs4ByteToArray(int inp, int destinationIndex, byte[] destinationArray)
        {
            unchecked
            {
                destinationArray[destinationIndex + 3] = (byte)(inp >> 24);
                destinationArray[destinationIndex + 2] = (byte)(inp >> 16);
                destinationArray[destinationIndex + 1] = (byte)(inp >> 8);
                destinationArray[destinationIndex + 0] = (byte)(inp);
            }
        }
    }
}
