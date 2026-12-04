#if HAS_SPAN
using System.Buffers;
#endif
using Contellation.Genaral.Enums.QRCoder;
using System.Collections;

namespace Contellation.Genaral.QRCoder
{
    internal sealed class ByteDataSegment : DataSegment
    {
        /// <summary>
        /// Whether to force UTF-8 encoding
        /// </summary>
        public bool ForceUtf8 { get; }

        /// <summary>
        /// Whether to include UTF-8 BOM
        /// </summary>
        public bool Utf8BOM { get; }

        /// <summary>
        /// The ECI mode to use
        /// </summary>
        public EciMode EciMode { get; }

        /// <summary>
        /// Whether this segment includes an ECI mode indicator
        /// </summary>
        public bool HasEciMode => EciMode != EciMode.Default;

        /// <summary>
        /// Gets the encoding mode (always Byte)
        /// </summary>
        public override EncodingMode EncodingMode => EncodingMode.Byte;

        /// <summary>
        /// Initializes a new instance of the ByteDataSegment class.
        /// </summary>
        /// <param name="text">The text to encode</param>
        /// <param name="forceUtf8">Whether to force UTF-8 encoding</param>
        /// <param name="utf8BOM">Whether to include UTF-8 BOM</param>
        /// <param name="eciMode">The ECI mode to use</param>
        public ByteDataSegment(string text, bool forceUtf8, bool utf8BOM, EciMode eciMode) : base(text)
        {
            ForceUtf8 = forceUtf8;
            Utf8BOM = utf8BOM;
            EciMode = eciMode;
        }

        /// <summary>
        /// Calculates the total bit length for this segment when encoded for a specific QR code version.
        /// </summary>
        /// <param name="version">The QR code version (1-40, or -1 to -4 for Micro QR)</param>
        /// <returns>The total number of bits required for this segment</returns>
        public override int GetBitLength(int version)
        {
            int modeIndicatorLength = HasEciMode ? 16 : 4;
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Byte);
            int dataBitLength = QRCodeGenerator.GetPlainTextToBinaryByteBitLength(Text, EciMode, Utf8BOM, ForceUtf8);
            int length = modeIndicatorLength + countIndicatorLength + dataBitLength;

            return length;
        }

        /// <summary>
        /// Writes this data segment to an existing BitArray at the specified index.
        /// </summary>
        /// <param name="bitArray">The target BitArray to write to</param>
        /// <param name="startIndex">The starting index in the BitArray</param>
        /// <param name="version">The QR code version (1-40, or -1 to -4 for Micro QR)</param>
        /// <returns>The next index in the BitArray after the last bit written</returns>
        public override int WriteTo(BitArray bitArray, int startIndex, int version)
        {
            var index = startIndex;

            // write eci mode if present
            if (HasEciMode)
            {
                index = QRCodeGenerator.DecToBin((int)EncodingMode.ECI, 4, bitArray, index);
                index = QRCodeGenerator.DecToBin((int)EciMode, 8, bitArray, index);
            }

            // write mode indicator
            index = QRCodeGenerator.DecToBin((int)EncodingMode.Byte, 4, bitArray, index);

            // write count indicator
            int dataBitLength = QRCodeGenerator.GetPlainTextToBinaryByteBitLength(Text, EciMode, Utf8BOM, ForceUtf8);
            int characterCount = dataBitLength / 8;
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Byte);
            index = QRCodeGenerator.DecToBin(characterCount, countIndicatorLength, bitArray, index);

            // write data directly to the bit array
            index = QRCodeGenerator.PlainTextToBinaryByte(Text, EciMode, Utf8BOM, ForceUtf8, bitArray, index);

            return index;
        }
    }
}
