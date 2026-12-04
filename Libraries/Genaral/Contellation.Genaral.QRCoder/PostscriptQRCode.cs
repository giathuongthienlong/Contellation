#if !NETSTANDARD1_3
using System.Drawing;
using System.Globalization;
using System.Text;
using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace Contellation.Genaral.QRCoder
{
    public class PostscriptQRCode : AbstractQRCode, IDisposable
    {
        public PostscriptQRCode() { }

        public PostscriptQRCode(QRCodeData data) : base(data) { }

        public string GetGraphic(int pointsPerModule, bool epsFormat = false)
        {
            var viewBox = new Size(pointsPerModule * QrCodeData.ModuleMatrix.Count, pointsPerModule * QrCodeData.ModuleMatrix.Count);
            return GetGraphic(viewBox, Color.Black, Color.White, true, epsFormat);
        }

        public string GetGraphic(int pointsPerModule, Color darkColor, Color lightColor, bool drawQuietZones = true, bool epsFormat = false)
        {
            var viewBox = new Size(pointsPerModule * QrCodeData.ModuleMatrix.Count, pointsPerModule * QrCodeData.ModuleMatrix.Count);
            return GetGraphic(viewBox, darkColor, lightColor, drawQuietZones, epsFormat);
        }

        public string GetGraphic(int pointsPerModule, string darkColorHex, string lightColorHex, bool drawQuietZones = true, bool epsFormat = false)
        {
            var viewBox = new Size(pointsPerModule * QrCodeData.ModuleMatrix.Count, pointsPerModule * QrCodeData.ModuleMatrix.Count);
            return GetGraphic(viewBox, darkColorHex, lightColorHex, drawQuietZones, epsFormat);
        }

        public string GetGraphic(Size viewBox, bool drawQuietZones = true, bool epsFormat = false) => GetGraphic(viewBox, Color.Black, Color.White, drawQuietZones, epsFormat);

        public string GetGraphic(Size viewBox, string darkColorHex, string lightColorHex, bool drawQuietZones = true, bool epsFormat = false)
            => GetGraphic(viewBox, ColorTranslator.FromHtml(darkColorHex), ColorTranslator.FromHtml(lightColorHex), drawQuietZones, epsFormat);

        public string GetGraphic(Size viewBox, Color darkColor, Color lightColor, bool drawQuietZones = true, bool epsFormat = false)
        {
            var offset = drawQuietZones ? 0 : 4;
            var drawableModulesCount = QrCodeData.ModuleMatrix.Count - (drawQuietZones ? 0 : offset * 2);
            var pointsPerModule = (double)Math.Min(viewBox.Width, viewBox.Height) / (double)drawableModulesCount;

            var header = epsFormat ? EPS_HEADER : PS_HEADER;
            var functions = epsFormat ? EPS_FUNCTIONS : PS_FUNCTIONS;
            var footer = epsFormat ? EPS_FOOTER : PS_FOOTER;

            var estimatedCapacity = header.Length + functions.Length + footer.Length +
                (drawableModulesCount * drawableModulesCount * 2) + // modules (either "f " or "b ")
                drawableModulesCount * 3 + // newlines ("nl\n")
                200; // embedded numbers
            var sb = new StringBuilder(estimatedCapacity);

            sb.AppendFormat(CultureInfo.InvariantCulture, header, [
                CleanSvgVal(viewBox.Width), CleanSvgVal(pointsPerModule)
            ]);
            sb.AppendFormat(CultureInfo.InvariantCulture, functions, [
                CleanSvgVal(darkColor.R /255.0), CleanSvgVal(darkColor.G /255.0), CleanSvgVal(darkColor.B /255.0),
            CleanSvgVal(lightColor.R /255.0), CleanSvgVal(lightColor.G /255.0), CleanSvgVal(lightColor.B /255.0),
            drawableModulesCount,
            CleanSvgVal(viewBox.Width), CleanSvgVal(pointsPerModule)
            ]);

            for (int xi = offset; xi < offset + drawableModulesCount; xi++)
            {
                if (xi > offset)
                    sb.Append("nl\n");
                for (int yi = offset; yi < offset + drawableModulesCount; yi++)
                {
                    sb.Append(QrCodeData.ModuleMatrix[xi][yi] ? "f " : "b ");
                }
            }
            sb.Append('\n');
            sb.Append(footer);
            return sb.ToString();
        }

        private static string CleanSvgVal(double input) => input.ToString("G7", CultureInfo.InvariantCulture);

        /* 
         * Note: line terminations here will encode differently based on which platform QRCoder was compiled on (CRLF vs LF); 
         * however, PostScript interpreters should handle both equally well. 
         * Standard PostScript header — includes media/page setup and setpagedevice (valid for standalone PS documents). 
         */
        private const string PS_HEADER = """
        %!PS-Adobe-3.0
        %%Creator: QRCoder.NET
        %%Title: QRCode
        %%DocumentData: Clean7Bit
        %%Origin: 0
        %%DocumentMedia: Default {0} {0} 0 () ()
        %%BoundingBox: 0 0 {0} {0}
        %%LanguageLevel: 2
        %%Pages: 1
        %%Page: 1 1
        %%EndComments
        %%BeginConstants
        /sz {0} def
        /sc {1} def
        %%EndConstants
        %%BeginFeature: *PageSize Default
        << /PageSize [ sz sz ] /ImagingBBox null >> setpagedevice
        %%EndFeature

        """;

        /* 
         * EPS header — omits %%DocumentMedia, %%Pages, %%Page, and setpagedevice, all of which are 
         * forbidden or inappropriate in Encapsulated PostScript (Adobe Technical Note #5002). 
         * Constants (sz, sc) and procedure definitions are emitted in EPS_FUNCTIONS below.
         */
        private const string EPS_HEADER = """
        %!PS-Adobe-3.0 EPSF-3.0
        %%Creator: QRCoder.NET
        %%Title: QRCode
        %%DocumentData: Clean7Bit
        %%BoundingBox: 0 0 {0} {0}
        %%LanguageLevel: 2
        %%EndComments

        """;

        private const string PS_FUNCTIONS = """
        %%BeginFunctions
        /csquare {{
            newpath
            0 0 moveto
            0 1 rlineto
            1 0 rlineto
            0 -1 rlineto
            closepath
            setrgbcolor
            fill
        }} def
        /f {{
            {0} {1} {2} csquare
            1 0 translate
        }} def
        /b {{
            1 0 translate
        }} def
        /background {{
            {3} {4} {5} csquare
        }} def
        /nl {{
            -{6} -1 translate
        }} def
        %%EndFunctions
        %%BeginBody
        0 0 moveto
        gsave
        sz sz scale
        background
        grestore
        gsave
        sc sc scale
        0 {6} 1 sub translate

        """;

        /* 
         * EPS variant: uses standard DSC %%BeginProlog/%%EndProlog for procedure definitions, 
         * %%BeginSetup/%%EndSetup for constants, and moves 0 0 moveto inside gsave so it does 
         * not leak the current point into the surrounding document. 
         */
        private const string EPS_FUNCTIONS = """
        %%BeginProlog
        7 dict begin
        /csquare {{
            newpath
            0 0 moveto
            0 1 rlineto
            1 0 rlineto
            0 -1 rlineto
            closepath
            setrgbcolor
            fill
        }} def
        /f {{
            {0} {1} {2} csquare
            1 0 translate
        }} def
        /b {{
            1 0 translate
        }} def
        /background {{
            {3} {4} {5} csquare
        }} def
        /nl {{
            -{6} -1 translate
        }} def
        %%EndProlog
        %%BeginSetup
        /sz {7} def
        /sc {8} def
        %%EndSetup
        gsave
        0 0 moveto
        sz sz scale
        background
        grestore
        gsave
        sc sc scale
        0 {6} 1 sub translate

        """;

        // Standard PostScript footer — showpage is required for standalone PS documents.
        private const string PS_FOOTER = """
        %%EndBody
        grestore
        showpage
        %%EOF

        """;

        /* 
         * EPS footer — showpage is forbidden in EPS files (Adobe Technical Note #5002). 
         * 'end' pops the private dictionary pushed in %%BeginProlog to avoid polluting the host dict stack.
         */
        private const string EPS_FOOTER = """
        grestore
        end
        %%EOF

        """;
    }
}
#endif
