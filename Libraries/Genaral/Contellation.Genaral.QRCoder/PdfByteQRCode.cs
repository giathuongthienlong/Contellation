using Contellation.General.Extensions.QRCoder;
using System.Globalization;
using System.Text;

namespace Contellation.Genaral.QRCoder
{
    public class PdfByteQRCode : AbstractQRCode, IDisposable
    {
        private readonly byte[] _pdfBinaryComment = new byte[] { 0x25, 0xe2, 0xe3, 0xcf, 0xd3 };

        public PdfByteQRCode() { }

        public PdfByteQRCode(QRCodeData data) : base(data) { }

        public byte[] GetGraphic(int pixelsPerModule) => GetGraphic(pixelsPerModule, "#000000", "#ffffff");

        public byte[] GetGraphic(int pixelsPerModule, string darkColorHtmlHex, string lightColorHtmlHex, int dpi = 150, long jpgQuality = 85)
        {
            // Get QR code dimensions
            var moduleCount = QrCodeData.ModuleMatrix.Count;
            var imgSize = moduleCount * pixelsPerModule;
            var pdfMediaSize = ToStr(imgSize * 72 / (float)dpi);

            // Parse colors
            var darkColor = darkColorHtmlHex.HexColorToByteArray();
            var lightColor = lightColorHtmlHex.HexColorToByteArray();
            var darkColorPdf = ColorToPdfRgb(darkColor);
            var lightColorPdf = ColorToPdfRgb(lightColor);

            //Create PDF document
            using var stream = new MemoryStream();
#if NETFRAMEWORK
        var writer = new StreamWriter(stream, System.Text.Encoding.ASCII);
#elif NET6_0_OR_GREATER
            var writer = new StreamWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
#else
        var writer = new StreamWriter(stream, System.Text.Encoding.ASCII, 1024, true);
#endif
            try
            {
                var xrefs = new List<long>();

                // PDF header - declares PDF version 1.5
                writer.Write("%PDF-1.5\r\n");
                writer.Flush();

                // Binary comment - ensures PDF is treated as binary file (prevents text mode corruption)
                stream.Write(_pdfBinaryComment, 0, _pdfBinaryComment.Length);
                writer.Write("\r\n");

                writer.Flush();
                xrefs.Add(stream.Position);

                // Object 1: Catalog - root of PDF document structure
                writer.Write(
                    ToStr(xrefs.Count) + " 0 obj\r\n" +       // Object number and generation number (0)
                    "<<\r\n" +                                // Begin dictionary
                    "/Type /Catalog\r\n" +                    // Declares this as the document catalog
                    "/Pages 2 0 R\r\n" +                      // References the Pages object (object 2)
                    ">>\r\n" +                                // End dictionary
                    "endobj\r\n"                              // End object
                );

                writer.Flush();
                xrefs.Add(stream.Position);

                // Object 2: Pages - defines page tree structure
                writer.Write(
                    ToStr(xrefs.Count) + " 0 obj\r\n" +   // Object number and generation number (0)
                    "<<\r\n" +                             // Begin dictionary
                    "/Count 1\r\n" +                       // Number of pages in document
                    "/Kids [ 3 0 R ]\r\n" +                // Kids must contain indirect references to Page objects
                    ">>\r\n" +                             // End dictionary
                    "endobj\r\n"                           // End object
                );

                // Content stream - PDF drawing instructions
                var scale = ToStr(imgSize * 72 / (float)dpi / moduleCount);                 // Scale factor to convert module units to PDF points
                var pathCommands = CreatePathFromModules();                                 // Create path from dark modules
                var content = "q\r\n" +                                                     // 'q' = Save graphics state
                    scale + " 0 0 -" + scale + " 0 " + pdfMediaSize + " cm\r\n" +           // 'cm' = Transformation matrix: scale X, scale & flip Y, translate to top
                    lightColorPdf + " rg\r\n" +                                             // 'rg' = Set RGB fill color for background
                    "0 0 " + ToStr(moduleCount) + " " + ToStr(moduleCount) + " re\r\n" +    // 're' = Rectangle covering entire QR code
                    "f\r\n" +                                                               // 'f' = Fill background
                    darkColorPdf + " rg\r\n" +                                              // 'rg' = Set RGB fill color for dark modules
                    pathCommands +                                                          // Add all dark module rectangles to path
                    "f*\r\n" +                                                              // 'f*' = Fill with even-odd rule
                    "Q";                                                                    // 'Q' = Restore graphics state

                writer.Flush();
                xrefs.Add(stream.Position);

                // Object 3: Page - indirect page object (Kids array must reference pages indirectly)
                writer.Write(
                    ToStr(xrefs.Count) + " 0 obj\r\n" +                                     // Object number and generation number (0)
                    "<<\r\n" +                                                              // Begin dictionary
                    "/Type /Page\r\n" +                                                     // Declares this as a page
                    "/Parent 2 0 R\r\n" +                                                   // References parent Pages object
                    "/MediaBox [0 0 " + pdfMediaSize + " " + pdfMediaSize + "]\r\n" +       // Page dimensions [x1 y1 x2 y2]
                    "/Resources << /ProcSet [ /PDF ] >>\r\n" +                              // Required resources: PDF operations only (no images)
                    "/Contents 4 0 R\r\n" +                                                 // References content stream (object 4)
                    ">>\r\n" +                                                              // End dictionary
                    "endobj\r\n"                                                            // End object
                );

                writer.Flush();
                xrefs.Add(stream.Position);

                // Object 4: Content stream - contains the drawing instructions
                writer.Write(
                    ToStr(xrefs.Count) + " 0 obj\r\n" +                                                   // Object number and generation number (0)
                    "<< /Length " + ToStr(System.Text.Encoding.ASCII.GetByteCount(content)) + " >>\r\n" + // Dictionary with stream length in bytes
                    "stream\r\n" +                                                                        // Begin stream data
                    content + "endstream\r\n" +                                                           // Stream content followed by end stream marker
                    "endobj\r\n"                                                                          // End object
                );

                writer.Flush();
                var startxref = checked((int)stream.Position);

                // Cross-reference table - maps object numbers to byte offsets
                writer.Write(
                    "xref\r\n" +                                   // Cross-reference table keyword
                    "0 " + ToStr(xrefs.Count + 1) + "\r\n" +       // First object number (0) and count of entries
                    "0000000000 65535 f\r\n"                       // Entry 0: always free, generation 65535, 'f' = free
                );

                // Write byte offset for each object
                foreach (var refValue in xrefs)
                {
                    // Write each entry as a 10-digit zero-padded byte offset, 5-digit zero-padded generation number (0), and 'n' = in use
                    writer.Write(checked((int)refValue).ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n\r\n");
                }

                // Trailer - provides location of catalog and xref table
                writer.Write(
                    "trailer\r\n" +                                    // Trailer keyword
                    "<<\r\n" +                                         // Begin trailer dictionary
                    "/Size " + ToStr(xrefs.Count + 1) + "\r\n" +       // Total number of entries in xref table
                    "/Root 1 0 R\r\n" +                                // Reference to catalog object
                    ">>\r\n" +                                         // End trailer dictionary
                    "startxref\r\n" +                                  // Start of xref keyword
                    ToStr(startxref) + "\r\n" +                        // Byte offset of xref table
                    "%%EOF"                                            // End of file marker
                );

                writer.Flush();
            }
            finally
            {
#if !NETFRAMEWORK
                writer.Dispose();
#endif
            }

            return stream.ToArray();
        }

        private string CreatePathFromModules()
        {
            var pathCommands = new StringBuilder();
            var matrix = QrCodeData.ModuleMatrix;
            var size = matrix.Count;

            for (int y = 0; y < size; y++)
            {
                int x = 0;
                while (x < size)
                {
                    // Skip light modules
                    if (!matrix[y][x])
                    {
                        x++;
                        continue;
                    }

                    // Found a dark module - find the run length
                    int startX = x;
                    while (x < size && matrix[y][x])
                    {
                        x++;
                    }

                    // Create a single rectangle for the entire run of dark modules
                    // Format: x y width height re
                    pathCommands.AppendInvariant(startX);
                    pathCommands.Append(' ');
                    pathCommands.AppendInvariant(y);
                    pathCommands.Append(' ');
                    pathCommands.AppendInvariant(x - startX);
                    pathCommands.Append(" 1 re\r\n");
                }
            }

            return pathCommands.ToString();
        }

        private static string ColorToPdfRgb(byte[] color)
        {
            if (color.Length != 3)
                throw new ArgumentException("Color must be a 3-byte RGB array", nameof(color));

            const float inv255 = 1 / 255f;
            var r = ToStr(color[0] * inv255);
            var g = ToStr(color[1] * inv255);
            var b = ToStr(color[2] * inv255);

            return r + " " + g + " " + b;
        }

        private static string ToStr(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string ToStr(float value) => value.ToString("G7", CultureInfo.InvariantCulture);
    }
}
