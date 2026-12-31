// Thêm mới: Bộ giải mã ma trận module QR theo chuẩn ISO/IEC 18004 (Format/Version Info, Unmask, De-interleave, Reed-Solomon, Numeric/Alphanumeric/Byte UTF-8/Kanji).
using Contellation.Genaral.Enums.QRCoder;
using Contellation.Genaral.Structs.QRCoder;
using System.Text;

namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Giải mã ma trận module nhị phân N x N thành dữ liệu văn bản hoàn chỉnh (hỗ trợ phiên bản 1-40, mọi mức sửa lỗi L/M/Q/H).
    /// </summary>
    internal static class QrBitMatrixDecoder
    {
        private const string AlphanumericChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        // Bảng 32 mã thông tin định dạng hợp lệ (đã XOR mặt nạ 0x5412): mỗi phần tử là (Mã 15-bit, 5-bit dữ liệu gốc).
        private static readonly (int MaskedBits, int DataBits)[] FormatInfoTable = BuildFormatInfoTable();

        // Bảng 34 mã thông tin phiên bản hợp lệ BCH(18, 6) cho phiên bản 7..40.
        private static readonly int[] VersionInfoTable = BuildVersionInfoTable();

        private static (int, int)[] BuildFormatInfoTable()
        {
            (int, int)[] table = new (int, int)[32];
            for (int data = 0; data < 32; data++)
            {
                int rem = data << 10;
                for (int bit = 14; bit >= 10; bit--)
                {
                    if (((rem >> bit) & 1) != 0)
                    {
                        rem ^= 0x537 << (bit - 10);
                    }
                }

                int full = ((data << 10) | rem) ^ 0x5412;
                table[data] = (full, data);
            }

            return table;
        }

        private static int[] BuildVersionInfoTable()
        {
            int[] table = new int[41];
            for (int v = 7; v <= 40; v++)
            {
                int rem = v << 12;
                for (int bit = 17; bit >= 12; bit--)
                {
                    if (((rem >> bit) & 1) != 0)
                    {
                        rem ^= 0x1F25 << (bit - 12);
                    }
                }

                table[v] = (v << 12) | rem;
            }

            return table;
        }

        /// <summary>Giải mã ma trận module N x N (<c>true</c> = module tối).</summary>
        public static En_QrDecodeResult? Decode(bool[,] matrix)
        {
            int dim = matrix.GetLength(0);
            if (dim != matrix.GetLength(1) || dim < 21 || dim > 177 || ((dim - 17) % 4) != 0)
            {
                return null;
            }

            int version = (dim - 17) / 4;
            if (version >= 7)
            {
                int? decodedVersion = ReadVersionInfo(matrix, dim);
                if (decodedVersion.HasValue && decodedVersion.Value >= 7 && decodedVersion.Value <= 40)
                {
                    if (decodedVersion.Value != version)
                    {
                        return null;
                    }
                }
            }

            (ECCLevel ecLevel, int maskPattern)? format = ReadFormatInfo(matrix, dim);
            if (!format.HasValue)
            {
                return null;
            }

            bool[,] functionMask = BuildFunctionMask(version, dim);
            byte[] rawCodewords = ReadCodewords(matrix, functionMask, dim, format.Value.maskPattern);

            ECCInfo eccInfo = CapacityTables.GetEccInfo(version, format.Value.ecLevel);
            int expectedTotalCodewords =
                eccInfo.BlocksInGroup1 * (eccInfo.CodewordsInGroup1 + eccInfo.ECCPerBlock) +
                eccInfo.BlocksInGroup2 * (eccInfo.CodewordsInGroup2 + eccInfo.ECCPerBlock);

            if (rawCodewords.Length < expectedTotalCodewords)
            {
                return null;
            }

            // Tách xen kẽ các khối dữ liệu + khối ECC và sửa lỗi Reed-Solomon từng khối.
            int totalBlocks = eccInfo.BlocksInGroup1 + eccInfo.BlocksInGroup2;
            byte[][] dataBlocks = new byte[totalBlocks][];
            byte[][] fullBlocks = new byte[totalBlocks][];

            for (int b = 0; b < totalBlocks; b++)
            {
                int dataLen = b < eccInfo.BlocksInGroup1 ? eccInfo.CodewordsInGroup1 : eccInfo.CodewordsInGroup2;
                dataBlocks[b] = new byte[dataLen];
                fullBlocks[b] = new byte[dataLen + eccInfo.ECCPerBlock];
            }

            int maxDataLen = Math.Max(eccInfo.CodewordsInGroup1, eccInfo.CodewordsInGroup2);
            int idx = 0;
            for (int col = 0; col < maxDataLen; col++)
            {
                for (int b = 0; b < totalBlocks; b++)
                {
                    if (col < dataBlocks[b].Length)
                    {
                        fullBlocks[b][col] = rawCodewords[idx++];
                    }
                }
            }

            for (int col = 0; col < eccInfo.ECCPerBlock; col++)
            {
                for (int b = 0; b < totalBlocks; b++)
                {
                    fullBlocks[b][dataBlocks[b].Length + col] = rawCodewords[idx++];
                }
            }

            int totalCorrected = 0;
            List<byte> correctedData = new(eccInfo.TotalDataCodewords);
            for (int b = 0; b < totalBlocks; b++)
            {
                int corrected = QrReedSolomonDecoder.Decode(fullBlocks[b], eccInfo.ECCPerBlock);
                if (corrected < 0)
                {
                    return null;
                }

                totalCorrected += corrected;
                int dataLen = dataBlocks[b].Length;
                for (int i = 0; i < dataLen; i++)
                {
                    correctedData.Add(fullBlocks[b][i]);
                }
            }

            (string text, byte[] payloadBytes)? decoded = DecodeDataSegments(correctedData.ToArray(), version);
            if (!decoded.HasValue)
            {
                return null;
            }

            return new En_QrDecodeResult
            {
                Text = decoded.Value.text,
                Version = version,
                ErrorCorrectionLevel = format.Value.ecLevel,
                MaskPattern = format.Value.maskPattern,
                CorrectedErrors = totalCorrected,
                RawBytes = decoded.Value.payloadBytes
            };
        }

        private static (ECCLevel EcLevel, int MaskPattern)? ReadFormatInfo(bool[,] matrix, int dim)
        {
            // Bản sao 1: xung quanh mẫu định vị trên-trái (MSB tại (8,0) .. LSB tại (0,8)).
            int bits1 = 0;
            int[] r1 = { 8, 8, 8, 8, 8, 8, 8, 8, 7, 5, 4, 3, 2, 1, 0 };
            int[] c1 = { 0, 1, 2, 3, 4, 5, 7, 8, 8, 8, 8, 8, 8, 8, 8 };
            for (int i = 0; i < 15; i++)
            {
                bits1 = (bits1 << 1) | (matrix[r1[i], c1[i]] ? 1 : 0);
            }

            // Bản sao 2: dọc dưới-trái và ngang trên-phải.
            int bits2 = 0;
            for (int i = 0; i < 7; i++)
            {
                bits2 = (bits2 << 1) | (matrix[dim - 1 - i, 8] ? 1 : 0);
            }

            for (int i = 0; i < 8; i++)
            {
                bits2 = (bits2 << 1) | (matrix[8, dim - 8 + i] ? 1 : 0);
            }

            int bestDiff = int.MaxValue;
            int bestData = -1;

            foreach ((int masked, int data) in FormatInfoTable)
            {
                int d1 = PopCount(bits1 ^ masked);
                if (d1 < bestDiff) { bestDiff = d1; bestData = data; }
                int d2 = PopCount(bits2 ^ masked);
                if (d2 < bestDiff) { bestDiff = d2; bestData = data; }
            }

            if (bestDiff > 3 || bestData < 0)
            {
                return null;
            }

            int ecBits = (bestData >> 3) & 0x3;
            int mask = bestData & 0x7;
            ECCLevel ecLevel = ecBits switch
            {
                0b01 => ECCLevel.L,
                0b00 => ECCLevel.M,
                0b11 => ECCLevel.Q,
                0b10 => ECCLevel.H,
                _ => ECCLevel.M
            };

            return (ecLevel, mask);
        }

        private static int? ReadVersionInfo(bool[,] matrix, int dim)
        {
            int bits1 = 0;
            for (int r = 5; r >= 0; r--)
            {
                for (int c = dim - 9; c >= dim - 11; c--)
                {
                    bits1 = (bits1 << 1) | (matrix[r, c] ? 1 : 0);
                }
            }

            int bits2 = 0;
            for (int c = 5; c >= 0; c--)
            {
                for (int r = dim - 9; r >= dim - 11; r--)
                {
                    bits2 = (bits2 << 1) | (matrix[r, c] ? 1 : 0);
                }
            }

            int bestDiff = int.MaxValue;
            int bestVer = -1;
            for (int v = 7; v <= 40; v++)
            {
                int target = VersionInfoTable[v];
                int d1 = PopCount(bits1 ^ target);
                if (d1 < bestDiff) { bestDiff = d1; bestVer = v; }
                int d2 = PopCount(bits2 ^ target);
                if (d2 < bestDiff) { bestDiff = d2; bestVer = v; }
            }

            return bestDiff <= 3 ? bestVer : null;
        }

        private static bool[,] BuildFunctionMask(int version, int dim)
        {
            bool[,] mask = new bool[dim, dim];

            // 3 mẫu định vị + viền trắng + vùng thông tin định dạng.
            MarkRect(mask, 0, 0, 9, 9);
            MarkRect(mask, 0, dim - 8, 9, 8);
            MarkRect(mask, dim - 8, 0, 8, 9);

            // Đường định thời (Timing patterns).
            for (int i = 0; i < dim; i++)
            {
                mask[6, i] = true;
                mask[i, 6] = true;
            }

            // Các mẫu căn chỉnh 5x5 cho phiên bản >= 2.
            if (version >= 2)
            {
                List<Structs.QRCoder.Point> positions = AlignmentPatterns.FromVersion(version).PatternPositions;
                foreach (Structs.QRCoder.Point p in positions)
                {
                    // Bỏ qua nếu trùng vùng mẫu định vị.
                    bool inTopLeft = p.X < 9 && p.Y < 9;
                    bool inTopRight = p.X + 4 >= dim - 8 && p.Y < 9;
                    bool inBottomLeft = p.X < 9 && p.Y + 4 >= dim - 8;
                    if (!inTopLeft && !inTopRight && !inBottomLeft)
                    {
                        MarkRect(mask, p.Y, p.X, 5, 5);
                    }
                }
            }

            // Vùng thông tin phiên bản 6x3 và 3x6 cho phiên bản >= 7.
            if (version >= 7)
            {
                MarkRect(mask, 0, dim - 11, 6, 3);
                MarkRect(mask, dim - 11, 0, 3, 6);
            }

            return mask;
        }

        private static void MarkRect(bool[,] mask, int top, int left, int height, int width)
        {
            int dim = mask.GetLength(0);
            for (int r = Math.Max(0, top); r < Math.Min(dim, top + height); r++)
            {
                for (int c = Math.Max(0, left); c < Math.Min(dim, left + width); c++)
                {
                    mask[r, c] = true;
                }
            }
        }

        private static byte[] ReadCodewords(bool[,] matrix, bool[,] functionMask, int dim, int maskPattern)
        {
            List<byte> result = new();
            int currentByte = 0;
            int bitsRead = 0;
            bool readingUp = true;

            for (int col = dim - 1; col > 0; col -= 2)
            {
                if (col == 6)
                {
                    col--;
                }

                for (int count = 0; count < dim; count++)
                {
                    int row = readingUp ? (dim - 1 - count) : count;
                    for (int offset = 0; offset < 2; offset++)
                    {
                        int c = col - offset;
                        if (!functionMask[row, c])
                        {
                            bool bit = matrix[row, c] ^ IsMasked(maskPattern, row, c);
                            currentByte = (currentByte << 1) | (bit ? 1 : 0);
                            bitsRead++;
                            if (bitsRead == 8)
                            {
                                result.Add((byte)currentByte);
                                currentByte = 0;
                                bitsRead = 0;
                            }
                        }
                    }
                }

                readingUp = !readingUp;
            }

            return result.ToArray();
        }

        private static bool IsMasked(int pattern, int r, int c) => pattern switch
        {
            0 => ((r + c) & 1) == 0,
            1 => (r & 1) == 0,
            2 => (c % 3) == 0,
            3 => ((r + c) % 3) == 0,
            4 => (((r / 2) + (c / 3)) & 1) == 0,
            5 => ((r * c) & 1) + ((r * c) % 3) == 0,
            6 => ((((r * c) & 1) + ((r * c) % 3)) & 1) == 0,
            7 => ((((r + c) & 1) + ((r * c) % 3)) & 1) == 0,
            _ => false
        };

        private static (string Text, byte[] RawBytes)? DecodeDataSegments(byte[] data, int version)
        {
            int bitPos = 0;
            int totalBits = data.Length * 8;
            StringBuilder sb = new();
            List<byte> allBytes = new();
            Encoding currentEncoding = Encoding.UTF8;

            while (bitPos + 4 <= totalBits)
            {
                int mode = ReadBits(data, ref bitPos, 4);
                if (mode == 0b0000)
                {
                    // Terminator.
                    break;
                }
                else if (mode == 0b0101 || mode == 0b1001)
                {
                    // FNC1 (First/Second position) — bỏ qua cờ điều khiển.
                    continue;
                }
                else if (mode == 0b0111)
                {
                    // ECI Assignment Number.
                    if (bitPos + 8 > totalBits) return null;
                    int first = ReadBits(data, ref bitPos, 8);
                    int eci;
                    if ((first & 0x80) == 0) eci = first & 0x7F;
                    else if ((first & 0xC0) == 0x80 && bitPos + 8 <= totalBits) eci = ((first & 0x3F) << 8) | ReadBits(data, ref bitPos, 8);
                    else if ((first & 0xE0) == 0xC0 && bitPos + 16 <= totalBits) eci = ((first & 0x1F) << 16) | ReadBits(data, ref bitPos, 16);
                    else return null;

                    currentEncoding = eci == 26 ? Encoding.UTF8 : Encoding.Latin1;
                }
                else if (mode == 0b0001)
                {
                    // Numeric mode.
                    int countBits = version <= 9 ? 10 : (version <= 26 ? 12 : 14);
                    if (bitPos + countBits > totalBits) return null;
                    int count = ReadBits(data, ref bitPos, countBits);

                    while (count >= 3)
                    {
                        if (bitPos + 10 > totalBits) return null;
                        int val = ReadBits(data, ref bitPos, 10);
                        if (val >= 1000) return null;
                        string s = val.ToString("D3");
                        sb.Append(s);
                        allBytes.AddRange(Encoding.ASCII.GetBytes(s));
                        count -= 3;
                    }

                    if (count == 2)
                    {
                        if (bitPos + 7 > totalBits) return null;
                        int val = ReadBits(data, ref bitPos, 7);
                        if (val >= 100) return null;
                        string s = val.ToString("D2");
                        sb.Append(s);
                        allBytes.AddRange(Encoding.ASCII.GetBytes(s));
                    }
                    else if (count == 1)
                    {
                        if (bitPos + 4 > totalBits) return null;
                        int val = ReadBits(data, ref bitPos, 4);
                        if (val >= 10) return null;
                        string s = val.ToString("D1");
                        sb.Append(s);
                        allBytes.AddRange(Encoding.ASCII.GetBytes(s));
                    }
                }
                else if (mode == 0b0010)
                {
                    // Alphanumeric mode.
                    int countBits = version <= 9 ? 9 : (version <= 26 ? 11 : 13);
                    if (bitPos + countBits > totalBits) return null;
                    int count = ReadBits(data, ref bitPos, countBits);

                    while (count >= 2)
                    {
                        if (bitPos + 11 > totalBits) return null;
                        int val = ReadBits(data, ref bitPos, 11);
                        int c1 = val / 45;
                        int c2 = val % 45;
                        if (c1 >= AlphanumericChars.Length || c2 >= AlphanumericChars.Length) return null;
                        sb.Append(AlphanumericChars[c1]).Append(AlphanumericChars[c2]);
                        allBytes.Add((byte)AlphanumericChars[c1]);
                        allBytes.Add((byte)AlphanumericChars[c2]);
                        count -= 2;
                    }

                    if (count == 1)
                    {
                        if (bitPos + 6 > totalBits) return null;
                        int val = ReadBits(data, ref bitPos, 6);
                        if (val >= AlphanumericChars.Length) return null;
                        sb.Append(AlphanumericChars[val]);
                        allBytes.Add((byte)AlphanumericChars[val]);
                    }
                }
                else if (mode == 0b0100)
                {
                    // Byte mode (mặc định UTF-8 để hỗ trợ tiếng Việt).
                    int countBits = version <= 9 ? 8 : 16;
                    if (bitPos + countBits > totalBits) return null;
                    int count = ReadBits(data, ref bitPos, countBits);
                    if (bitPos + count * 8 > totalBits) return null;

                    byte[] segment = new byte[count];
                    for (int i = 0; i < count; i++)
                    {
                        segment[i] = (byte)ReadBits(data, ref bitPos, 8);
                    }

                    allBytes.AddRange(segment);
                    sb.Append(currentEncoding.GetString(segment));
                }
                else if (mode == 0b1000)
                {
                    // Kanji mode (13 bit / ký tự Shift-JIS).
                    int countBits = version <= 9 ? 8 : (version <= 26 ? 10 : 12);
                    if (bitPos + countBits > totalBits) return null;
                    int count = ReadBits(data, ref bitPos, countBits);
                    if (bitPos + count * 13 > totalBits) return null;

                    byte[] sjisBytes = new byte[count * 2];
                    for (int i = 0; i < count; i++)
                    {
                        int val = ReadBits(data, ref bitPos, 13);
                        int assembled = ((val / 0xC0) << 8) | (val % 0xC0);
                        assembled += assembled < 0x1F00 ? 0x8140 : 0xC140;
                        sjisBytes[i * 2] = (byte)(assembled >> 8);
                        sjisBytes[i * 2 + 1] = (byte)(assembled & 0xFF);
                    }

                    allBytes.AddRange(sjisBytes);
                    sb.Append(Encoding.Latin1.GetString(sjisBytes));
                }
                else
                {
                    return null;
                }
            }

            string text = sb.ToString();
            return text.Length > 0 ? (text, allBytes.ToArray()) : null;
        }

        private static int ReadBits(byte[] data, ref int bitPos, int count)
        {
            int val = 0;
            for (int i = 0; i < count; i++)
            {
                int byteIdx = bitPos >> 3;
                int bitInByte = 7 - (bitPos & 7);
                val = (val << 1) | ((data[byteIdx] >> bitInByte) & 1);
                bitPos++;
            }

            return val;
        }

        private static int PopCount(int value)
        {
            int count = 0;
            while (value != 0)
            {
                value &= value - 1;
                count++;
            }

            return count;
        }
    }
}
