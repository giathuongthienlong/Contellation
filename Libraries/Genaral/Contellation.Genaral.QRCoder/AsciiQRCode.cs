using System.Text;

namespace Contellation.Genaral.QRCoder
{
    public class AsciiQRCode : AbstractQRCode, IDisposable
    {
        public AsciiQRCode() { }

        public AsciiQRCode(QRCodeData data) : base(data) { }

        /// <returns></returns>
        public string GetGraphic(int repeatPerModule, string darkColorString = "██", string whiteSpaceString = "  ", bool drawQuietZones = true, string endOfLine = "\n")
        {
            if (repeatPerModule < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(repeatPerModule), "The repeatPerModule parameter must be 1 or greater.");
            }
            return string.Join(endOfLine, GetLineByLineGraphic(repeatPerModule, darkColorString, whiteSpaceString, drawQuietZones));
        }

        public string[] GetLineByLineGraphic(int repeatPerModule, string darkColorString = "██", string whiteSpaceString = "  ", bool drawQuietZones = true)
        {
            //We need to adjust the repeatPerModule based on number of characters in darkColorString
            //(we assume whiteSpaceString has the same number of characters)
            //to keep the QR code as square as possible.
            var quietZonesModifier = (drawQuietZones ? 0 : 8);
            var quietZonesOffset = (int)(quietZonesModifier * 0.5);
            var adjustmentValueForNumberOfCharacters = darkColorString.Length / 2 != 1 ? darkColorString.Length / 2 : 0;
            var verticalNumberOfRepeats = repeatPerModule + adjustmentValueForNumberOfCharacters;
            var sideLength = (QrCodeData.ModuleMatrix.Count - quietZonesModifier) * verticalNumberOfRepeats;
            var qrCode = new string[sideLength];
            var lineCapacity = (QrCodeData.ModuleMatrix.Count - quietZonesModifier) * repeatPerModule * darkColorString.Length;
#if HAS_SPAN
        if (darkColorString.Length == whiteSpaceString.Length && lineCapacity < 510)
        {
            Span<char> row = stackalloc char[512].Slice(0, lineCapacity);
            for (var y = 0; y < sideLength; y++)
            {
                var offset = 0;
                for (var x = 0; x < QrCodeData.ModuleMatrix.Count - quietZonesModifier; x++)
                {
                    var module = QrCodeData.ModuleMatrix[((y + verticalNumberOfRepeats) / verticalNumberOfRepeats - 1) + quietZonesOffset][x + quietZonesOffset];
                    for (var i = 0; i < repeatPerModule; i++)
                    {
                        var sourceSpan = module ? darkColorString.AsSpan() : whiteSpaceString.AsSpan();
                        var targetSpan = row.Slice(offset, darkColorString.Length);
                        sourceSpan.CopyTo(targetSpan);
                        offset += darkColorString.Length;
                    }
                }
                qrCode[y] = row.ToString();
            }
            return qrCode;
        }
#endif
            var lineBuilder = new StringBuilder(lineCapacity);
            for (var y = 0; y < sideLength; y++)
            {
                for (var x = 0; x < QrCodeData.ModuleMatrix.Count - quietZonesModifier; x++)
                {
                    var module = QrCodeData.ModuleMatrix[((y + verticalNumberOfRepeats) / verticalNumberOfRepeats - 1) + quietZonesOffset][x + quietZonesOffset];
                    for (var i = 0; i < repeatPerModule; i++)
                    {
                        lineBuilder.Append(module ? darkColorString : whiteSpaceString);
                    }
                }
                qrCode[y] = lineBuilder.ToString();
                lineBuilder.Length = 0;
            }
            return qrCode;
        }

        public string GetGraphicSmall(bool drawQuietZones = true, bool invert = false, string endOfLine = "\n")
        {
            bool BLACK = true, WHITE = false;

            var palette = new
            {
                WHITE_ALL = "\u2588",
                WHITE_BLACK = "\u2580",
                BLACK_WHITE = "\u2584",
                BLACK_ALL = " ",
            };

            var moduleData = QrCodeData.ModuleMatrix;
            var sbSize = (moduleData.Count + endOfLine.Length) * (int)Math.Ceiling(moduleData.Count / 2.0) - 1;
            var lineBuilder = new StringBuilder(sbSize);

            var quietZonesModifier = (drawQuietZones ? 0 : 8);
            var quietZonesOffset = (int)(quietZonesModifier * 0.5);
            var sideLength = (moduleData.Count - quietZonesModifier);

            for (var row = 0; row < sideLength; row += 2)
            {
                for (var col = 0; col < sideLength; col++)
                {
                    var current = moduleData[row + quietZonesOffset][col + quietZonesOffset] ^ invert;
                    var nextRowId = row + quietZonesOffset + 1;

                    // Set next to whitespace "color"
                    var next = BLACK;
                    // Fill next with value, if in data range
                    if (nextRowId < QrCodeData.ModuleMatrix.Count)
                        next = moduleData[nextRowId][col + quietZonesOffset] ^ invert;

                    if (current == WHITE && next == WHITE)
                        lineBuilder.Append(palette.WHITE_ALL);
                    else if (current == WHITE && next == BLACK)
                        lineBuilder.Append(palette.WHITE_BLACK);
                    else if (current == BLACK && next == WHITE)
                        lineBuilder.Append(palette.BLACK_WHITE);
                    else
                        lineBuilder.Append(palette.BLACK_ALL);
                }
                if (row + 2 < sideLength)
                    lineBuilder.Append(endOfLine);
            }
            return lineBuilder.ToString();
        }
    }
}
