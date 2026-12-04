using Contellation.Genaral.Enums.QRCoder;
using System.Collections;

namespace Contellation.Genaral.QRCoder
{
    internal sealed class OptimizedLatin1DataSegment : DataSegment
    {
        public static bool CanEncode(string plainText) => QRCodeGenerator.IsValidISO(plainText);

        public override EncodingMode EncodingMode => EncodingMode.Byte;

        public OptimizedLatin1DataSegment(string plainText) : base(plainText) { }

        public override int GetBitLength(int version)
        {
            if (string.IsNullOrEmpty(Text))
                return 0;

            var totalBits = 0;
            var mode = SelectInitialMode(Text, 0, version);
            var startPos = 0;

            do
            {
                // Find the extent of the current mode
                EncodingMode nextMode;
                var segmentEnd = mode switch
                {
                    EncodingMode.Byte => ProcessByteMode(Text, startPos, version, out nextMode),
                    EncodingMode.Alphanumeric => ProcessAlphanumericMode(Text, startPos, version, out nextMode),
                    EncodingMode.Numeric => ProcessNumericMode(Text, startPos, version, out nextMode),
                    _ => throw new InvalidOperationException("Unsupported encoding mode")
                };

                var segmentLength = segmentEnd - startPos;
                totalBits += mode switch
                {
                    EncodingMode.Numeric => NumericDataSegment.GetBitLength(segmentLength, version),
                    EncodingMode.Alphanumeric => AlphanumericDataSegment.GetBitLength(segmentLength, version),
                    EncodingMode.Byte => GetByteBitLength(segmentLength, version),
                    _ => throw new InvalidOperationException("Unsupported encoding mode")
                };

                // Move to the next segment
                startPos = segmentEnd;
                mode = nextMode;
            }
            while (startPos < Text.Length);

            return totalBits;
        }

        private static int GetByteBitLength(int textLength, int version)
        {
            int modeIndicatorLength = 4;
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Byte);
            int dataLength = textLength * 8; // ISO-8859-1 encoding
            return modeIndicatorLength + countIndicatorLength + dataLength;
        }

        public override int WriteTo(BitArray bitArray, int startIndex, int version)
        {
            if (string.IsNullOrEmpty(Text))
                return startIndex;

            var bitIndex = startIndex;
            var mode = SelectInitialMode(Text, 0, version);
            var startPos = 0;

            do
            {
                // Find the extent of the current mode
                EncodingMode nextMode;
                var segmentEnd = mode switch
                {
                    EncodingMode.Byte => ProcessByteMode(Text, startPos, version, out nextMode),
                    EncodingMode.Alphanumeric => ProcessAlphanumericMode(Text, startPos, version, out nextMode),
                    EncodingMode.Numeric => ProcessNumericMode(Text, startPos, version, out nextMode),
                    _ => throw new InvalidOperationException("Unsupported encoding mode")
                };

                var segmentLength = segmentEnd - startPos;
                bitIndex = mode switch
                {
                    EncodingMode.Numeric => NumericDataSegment.WriteTo(Text, startPos, segmentLength, bitArray, bitIndex, version),
                    EncodingMode.Alphanumeric => AlphanumericDataSegment.WriteTo(Text, startPos, segmentLength, bitArray, bitIndex, version),
                    EncodingMode.Byte => WriteByteSegment(Text, startPos, segmentLength, bitArray, bitIndex, version),
                    _ => throw new InvalidOperationException("Unsupported encoding mode")
                };

                // Move to the next segment
                startPos = segmentEnd;
                mode = nextMode;
            }
            while (startPos < Text.Length);

            return bitIndex;
        }

        private static int WriteByteSegment(string text, int offset, int length, BitArray bitArray, int bitIndex, int version)
        {
            // write mode indicator
            bitIndex = QRCodeGenerator.DecToBin((int)EncodingMode.Byte, 4, bitArray, bitIndex);

            // write count indicator
            int countIndicatorLength = QRCodeGenerator.GetCountIndicatorLength(version, EncodingMode.Byte);
            bitIndex = QRCodeGenerator.DecToBin(length, countIndicatorLength, bitArray, bitIndex);

            // write data - encode as ISO-8859-1
            for (int i = 0; i < length; i++)
            {
                bitIndex = QRCodeGenerator.DecToBin(text[offset + i], 8, bitArray, bitIndex);
            }

            return bitIndex;
        }

        // Selects the initial encoding mode based on the first character(s) of the input.
        // Implements rules from ISO/IEC 18004:2015 Annex J.2 section a.
        private static EncodingMode SelectInitialMode(string text, int startPos, int version)
        {
            var c = text[startPos];

            // Rule a.1: If initial input data is in the exclusive subset of the Byte character set, select Byte mode
            if (!IsAlphanumeric(c))
                return EncodingMode.Byte;

            // Rule a.4: If initial data is numeric, AND if there are less than [4,4,5] characters followed by data from the
            // exclusive subset of the Byte character set, THEN select Byte mode
            if (IsNumeric(c))
            {
                var numericCount = CountConsecutive(text, startPos, IsNumeric);
                var threshold = GetBreakpoint(version, 4, 4, 5);
                if (numericCount < threshold)
                {
                    var nextPos = startPos + numericCount;
                    if (nextPos < text.Length && !IsAlphanumeric(text[nextPos]))
                        return EncodingMode.Byte;
                }
                // ELSE IF there are less than [7-9] characters followed by data from the exclusive subset of the Alphanumeric character set
                // THEN select Alphanumeric mode ELSE select Numeric mode
                threshold = GetBreakpoint(version, 7, 8, 9);
                if (numericCount < threshold)
                {
                    var nextPos = startPos + numericCount;
                    if (nextPos < text.Length && IsAlphanumeric(text[nextPos]))
                        return EncodingMode.Alphanumeric;
                }
                return EncodingMode.Numeric;
            }

            // Rule a.3: If initial input data is in the exclusive subset of the Alphanumeric character set AND if there are
            // less than [6-8] characters followed by data from the remainder of the Byte character set, THEN select Byte mode
            var alphanumericCount = CountConsecutive(text, startPos, IsAlphanumeric);
            var alphaThreshold = GetBreakpoint(version, 6, 7, 8);
            if (alphanumericCount < alphaThreshold)
            {
                var nextPos = startPos + alphanumericCount;
                if (nextPos < text.Length && !IsAlphanumeric(text[nextPos]))
                    return EncodingMode.Byte;
            }
            return EncodingMode.Alphanumeric;
        }

        // Processes text in Byte mode and determines when to switch to another mode.
        // Implements rules from ISO/IEC 18004:2015 Annex J.2 section b.
        private static int ProcessByteMode(string text, int startPos, int version, out EncodingMode nextMode)
        {
            var pos = startPos;

            var numericThreshold = GetBreakpoint(version, 6, 8, 9);
            var alphaThreshold = GetBreakpoint(version, 11, 15, 16);
            while (pos < text.Length)
            {
                var c = text[pos];

                // Rule b.3: If a sequence of at least [6,8,9] Numeric characters occurs before more data from the exclusive subset of the Byte character set, switch to Numeric mode
                var numericCount = CountConsecutive(text, pos, IsNumeric);
                if (numericCount >= numericThreshold)
                {
                    nextMode = EncodingMode.Numeric;
                    return pos;
                }

                // Rule b.2: If a sequence of at least [11,15,16] character from the exclusive subset of the Alphanumeric character set occurs before more data from the exclusive subset of the Byte character set, switch to Alphanumeric mode
                var alphanumericCount = CountConsecutive(text, pos, IsAlphanumeric);
                if (alphanumericCount >= alphaThreshold)
                {
                    nextMode = EncodingMode.Alphanumeric;
                    return pos;
                }

                // Continue in Byte mode
                pos++;
            }

            nextMode = EncodingMode.Byte;
            return pos;
        }

        // Processes text in Alphanumeric mode and determines when to switch to another mode.
        // Implements rules from ISO/IEC 18004:2015 Annex J.2 section c.
        private static int ProcessAlphanumericMode(string text, int startPos, int version, out EncodingMode nextMode)
        {
            var pos = startPos;

            var threshold = GetBreakpoint(version, 13, 15, 17);
            while (pos < text.Length)
            {
                var c = text[pos];

                // Rule c.2: If one or more characters from the exclusive subset of the Byte character set occurs, switch to Byte mode
                if (!IsAlphanumeric(c))
                {
                    nextMode = EncodingMode.Byte;
                    return pos;
                }

                // Rule c.3: If a sequence of at least [13,15,17] Numeric characters occurs before more data from the exclusive subset of the Alphanumeric character set, switch to Numeric mode
                var numericCount = CountConsecutive(text, pos, IsNumeric);
                if (numericCount >= threshold)
                {
                    nextMode = EncodingMode.Numeric;
                    return pos;
                }

                // Continue in Alphanumeric mode
                pos++;
            }

            nextMode = EncodingMode.Alphanumeric;
            return pos;
        }

        // Processes text in Numeric mode and determines when to switch to another mode.
        // Implements rules from ISO/IEC 18004:2015 Annex J.2 section d.
        private static int ProcessNumericMode(string text, int startPos, int version, out EncodingMode nextMode)
        {
            var pos = startPos;

            while (pos < text.Length)
            {
                var c = text[pos];

                // Rule d.2: If one or more characters from the exclusive subset of the Byte character set occurs, switch to Byte mode
                // Rule d.3: If one or more characters from the exclusive subset of the Alphanumeric character set occurs, switch to Alphanumeric mode

                // Replaced by using the more intelligent intial mode logic:
                if (!IsNumeric(c))
                {
                    nextMode = SelectInitialMode(text, pos, version);
                    return pos;
                }

                // Continue in Numeric mode
                pos++;
            }

            nextMode = EncodingMode.Numeric;
            return pos;
        }

        // Gets the appropriate breakpoint value based on QR code version.
        // ISO/IEC 18004:2015 Annex J.2 specifies different thresholds for different version ranges:
        // - Versions 1-9: Use v1_9 value
        // - Versions 10-26: Use v10_26 value
        // - Versions 27-40: Use v27_40 value
        private static int GetBreakpoint(int version, int v1_9, int v10_26, int v27_40)
        {
            if (version < 10)
                return v1_9;
            else if (version < 27)
                return v10_26;
            else
                return v27_40;
        }

        // Counts consecutive characters matching a predicate starting from a position.
        private static int CountConsecutive(string text, int startPos, Func<char, bool> predicate)
        {
            var count = 0;
            for (var i = startPos; i < text.Length && predicate(text[i]); i++)
                count++;
            return count;
        }

        // Checks if a character is numeric (0-9).
        private static bool IsNumeric(char c) => QRCodeGenerator.IsInRange(c, '0', '9');

        // Checks if a character is alphanumeric (can be encoded in alphanumeric mode).
        private static bool IsAlphanumeric(char c) => AlphanumericEncoder.CanEncode(c);
    }
}
