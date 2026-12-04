using Contellation.Genaral.Enums.QRCoder;
using System.Collections;

namespace Contellation.Genaral.QRCoder
{
    internal sealed class NumericDataSegment : DataSegment
    {
        public override EncodingMode EncodingMode => EncodingMode.Numeric;

        public NumericDataSegment(string numericText) : base(numericText) { }

        public override int GetBitLength(int version)
        {
            return GetBitLength(Text.Length, version);
        }

        public static int GetBitLength(int textLength, int version)
        {
            int modeIndicatorLength = 4;
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Numeric);
            int dataLength = textLength / 3 * 10 + (textLength % 3 == 1 ? 4 : textLength % 3 == 2 ? 7 : 0);
            int length = modeIndicatorLength + countIndicatorLength + dataLength;

            return length;
        }

        public override int WriteTo(BitArray bitArray, int startIndex, int version)
        {
            return WriteTo(Text, 0, Text.Length, bitArray, startIndex, version);
        }

        public static int WriteTo(string text, int startIndex, int length, BitArray bitArray, int bitIndex, int version)
        {
            var index = bitIndex;

            // write mode indicator
            index = QRCodeGenerator.DecToBin((int)EncodingMode.Numeric, 4, bitArray, index);

            // write count indicator
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Numeric);
            index = QRCodeGenerator.DecToBin(length, countIndicatorLength, bitArray, index);

            // write data - encode numeric text
            index = QRCodeGenerator.PlainTextToBinaryNumeric(text, startIndex, length, bitArray, index);

            return index;
        }
    }
}
