// Thêm mới: Bộ dò tìm 3 mẫu định vị QR (tỷ lệ 1:1:3:1:1), sắp xếp góc định hướng và tìm mẫu căn chỉnh góc dưới phải.
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Dò tìm các mẫu định vị (Finder Patterns) và mẫu căn chỉnh (Alignment Pattern) trên ảnh nhị phân.
    /// </summary>
    internal static class QrFinderDetector
    {
        /// <summary>Tìm danh sách các ứng viên mẫu định vị trong ảnh nhị phân.</summary>
        public static List<QrFinderPattern> FindPatterns(bool[] bits, int width, int height)
        {
            List<QrFinderPattern> candidates = new();
            int skip = Math.Max(1, (3 * height) / (4 * 97));
            int[] stateCount = new int[5];

            for (int y = skip - 1; y < height; y += skip)
            {
                Array.Clear(stateCount, 0, 5);
                int currentState = 0;
                int rowOffset = y * width;

                for (int x = 0; x < width; x++)
                {
                    if (bits[rowOffset + x])
                    {
                        // Pixel tối.
                        if ((currentState & 1) == 1)
                        {
                            currentState++;
                        }

                        stateCount[currentState]++;
                    }
                    else
                    {
                        // Pixel sáng.
                        if ((currentState & 1) == 0)
                        {
                            if (currentState == 4)
                            {
                                if (FoundPatternCross(stateCount))
                                {
                                    HandlePossibleCenter(bits, width, height, stateCount, y, x, candidates);
                                }

                                stateCount[0] = stateCount[2];
                                stateCount[1] = stateCount[3];
                                stateCount[2] = stateCount[4];
                                stateCount[3] = 1;
                                stateCount[4] = 0;
                                currentState = 3;
                            }
                            else
                            {
                                currentState++;
                                stateCount[currentState]++;
                            }
                        }
                        else
                        {
                            stateCount[currentState]++;
                        }
                    }
                }

                if (FoundPatternCross(stateCount))
                {
                    HandlePossibleCenter(bits, width, height, stateCount, y, width, candidates);
                }
            }

            candidates.Sort((a, b) => b.Count.CompareTo(a.Count));
            return candidates;
        }

        /// <summary>
        /// Chọn các bộ 3 mẫu định vị hợp lệ nhất và sắp theo thứ tự (TopLeft, TopRight, BottomLeft).
        /// </summary>
        public static List<(QrFinderPattern TopLeft, QrFinderPattern TopRight, QrFinderPattern BottomLeft)> SelectTriplets(List<QrFinderPattern> patterns)
        {
            List<(QrFinderPattern, QrFinderPattern, QrFinderPattern, double Score)> scored = new();
            int limit = Math.Min(patterns.Count, 12);

            for (int i = 0; i < limit; i++)
            {
                for (int j = i + 1; j < limit; j++)
                {
                    for (int k = j + 1; k < limit; k++)
                    {
                        QrFinderPattern p0 = patterns[i];
                        QrFinderPattern p1 = patterns[j];
                        QrFinderPattern p2 = patterns[k];

                        double avgMod = (p0.ModuleSize + p1.ModuleSize + p2.ModuleSize) / 3.0;
                        if (Math.Abs(p0.ModuleSize - avgMod) > avgMod * 0.45 ||
                            Math.Abs(p1.ModuleSize - avgMod) > avgMod * 0.45 ||
                            Math.Abs(p2.ModuleSize - avgMod) > avgMod * 0.45)
                        {
                            continue;
                        }

                        (QrFinderPattern tl, QrFinderPattern tr, QrFinderPattern bl, double d1, double d2, double hyp) = OrderTriplet(p0, p1, p2);
                        double ratio = Math.Max(d1, d2) / Math.Max(1e-6, Math.Min(d1, d2));
                        if (ratio > 1.35)
                        {
                            continue;
                        }

                        double expectedHyp = Math.Sqrt(d1 * d1 + d2 * d2);
                        double hypErr = Math.Abs(hyp - expectedHyp) / Math.Max(1e-6, expectedHyp);
                        if (hypErr > 0.25)
                        {
                            continue;
                        }

                        double estDim = ((d1 + d2) / (2.0 * avgMod)) + 7.0;
                        if (estDim < 19 || estDim > 185)
                        {
                            continue;
                        }

                        double score = hypErr * 3.0 + (ratio - 1.0) * 2.0 - Math.Min(10, p0.Count + p1.Count + p2.Count) * 0.05;
                        scored.Add((tl, tr, bl, score));
                    }
                }
            }

            scored.Sort((a, b) => a.Score.CompareTo(b.Score));
            List<(QrFinderPattern, QrFinderPattern, QrFinderPattern)> result = new();
            for (int i = 0; i < Math.Min(scored.Count, 6); i++)
            {
                result.Add((scored[i].Item1, scored[i].Item2, scored[i].Item3));
            }

            return result;
        }

        /// <summary>Ước lượng kích thước ma trận N = 4*V + 17 từ khoảng cách 3 mẫu định vị.</summary>
        public static int EstimateDimension(QrFinderPattern tl, QrFinderPattern tr, QrFinderPattern bl)
        {
            double avgMod = (tl.ModuleSize + tr.ModuleSize + bl.ModuleSize) / 3.0;
            double dTop = Distance(tl.X, tl.Y, tr.X, tr.Y);
            double dLeft = Distance(tl.X, tl.Y, bl.X, bl.Y);
            int raw = (int)Math.Round(((dTop + dLeft) / (2.0 * avgMod))) + 7;
            int mod = raw & 3;
            if (mod == 0) raw++;
            else if (mod == 2) raw--;
            else if (mod == 3) raw += 2;
            return Math.Clamp(raw, 21, 177);
        }

        /// <summary>Tìm tâm mẫu căn chỉnh (5x5, tỷ lệ tối:sáng:tối 1:1:1) quanh vị trí dự đoán góc dưới phải.</summary>
        public static (double X, double Y)? FindAlignmentPattern(
            bool[] bits, int width, int height,
            double estX, double estY, double moduleSize, double searchRadius)
        {
            int left = Math.Max(0, (int)(estX - searchRadius));
            int right = Math.Min(width - 1, (int)(estX + searchRadius));
            int top = Math.Max(0, (int)(estY - searchRadius));
            int bottom = Math.Min(height - 1, (int)(estY + searchRadius));

            double bestDist = double.MaxValue;
            (double X, double Y)? best = null;
            int[] counts = new int[3];

            for (int y = top; y <= bottom; y++)
            {
                Array.Clear(counts, 0, 3);
                int state = 0;
                int rowOffset = y * width;

                for (int x = left; x <= right; x++)
                {
                    bool dark = bits[rowOffset + x];
                    if (!dark)
                    {
                        // Pixel sáng: thuộc state 0 (viền trắng trái) hoặc state 2 (viền trắng phải).
                        if (state == 1)
                        {
                            state = 2;
                            counts[2] = 1;
                        }
                        else
                        {
                            counts[state]++;
                        }
                    }
                    else
                    {
                        // Pixel tối: nếu vừa hoàn thành chuỗi sáng(0)-tối(1)-sáng(2) thì kiểm tra tỷ lệ 1:1:1.
                        if (state == 2)
                        {
                            if (FoundAlignmentCross(counts, moduleSize))
                            {
                                double cx = x - counts[2] - counts[1] / 2.0;
                                double? cy = CrossCheckAlignmentVertical(bits, width, height, y, (int)Math.Round(cx), counts[1], moduleSize);
                                if (cy.HasValue)
                                {
                                    double dist = Distance(cx, cy.Value, estX, estY);
                                    if (dist < bestDist)
                                    {
                                        bestDist = dist;
                                        best = (cx, cy.Value);
                                    }
                                }
                            }

                            counts[0] = counts[2];
                            counts[1] = 1;
                            counts[2] = 0;
                            state = 1;
                        }
                        else if (state == 0)
                        {
                            if (counts[0] > 0)
                            {
                                state = 1;
                                counts[1] = 1;
                            }
                        }
                        else
                        {
                            counts[1]++;
                        }
                    }
                }
            }

            return best;
        }

        private static bool FoundPatternCross(int[] stateCount)
        {
            int total = stateCount[0] + stateCount[1] + stateCount[2] + stateCount[3] + stateCount[4];
            if (total < 7)
            {
                return false;
            }

            double moduleSize = total / 7.0;
            double maxVariance = moduleSize * 0.55;
            return Math.Abs(moduleSize - stateCount[0]) < maxVariance &&
                   Math.Abs(moduleSize - stateCount[1]) < maxVariance &&
                   Math.Abs(3.0 * moduleSize - stateCount[2]) < 3.0 * maxVariance &&
                   Math.Abs(moduleSize - stateCount[3]) < maxVariance &&
                   Math.Abs(moduleSize - stateCount[4]) < maxVariance;
        }

        private static bool FoundAlignmentCross(int[] counts, double moduleSize)
        {
            double maxVariance = moduleSize * 0.85;
            return counts[0] > 0 && counts[1] > 0 && counts[2] > 0 &&
                   Math.Abs(moduleSize - counts[0]) < maxVariance &&
                   Math.Abs(moduleSize - counts[1]) < maxVariance &&
                   Math.Abs(moduleSize - counts[2]) < maxVariance;
        }

        private static void HandlePossibleCenter(
            bool[] bits, int width, int height, int[] stateCount, int y, int xEnd, List<QrFinderPattern> candidates)
        {
            int total = stateCount[0] + stateCount[1] + stateCount[2] + stateCount[3] + stateCount[4];
            double centerX = xEnd - stateCount[4] - stateCount[3] - stateCount[2] / 2.0;
            double? centerY = CrossCheckVertical(bits, width, height, y, (int)Math.Round(centerX), stateCount[2], total);
            if (!centerY.HasValue)
            {
                return;
            }

            double? refinedX = CrossCheckHorizontal(bits, width, height, (int)Math.Round(centerX), (int)Math.Round(centerY.Value), stateCount[2], total);
            if (!refinedX.HasValue)
            {
                return;
            }

            if (!CrossCheckDiagonal(bits, width, height, (int)Math.Round(centerY.Value), (int)Math.Round(refinedX.Value), total / 7.0))
            {
                return;
            }

            double estimatedModule = total / 7.0;
            for (int i = 0; i < candidates.Count; i++)
            {
                QrFinderPattern existing = candidates[i];
                if (Math.Abs(existing.Y - centerY.Value) <= estimatedModule * 1.5 &&
                    Math.Abs(existing.X - refinedX.Value) <= estimatedModule * 1.5 &&
                    Math.Abs(existing.ModuleSize - estimatedModule) <= Math.Max(1.0, existing.ModuleSize * 0.5))
                {
                    existing.Merge(refinedX.Value, centerY.Value, estimatedModule);
                    return;
                }
            }

            candidates.Add(new QrFinderPattern(refinedX.Value, centerY.Value, estimatedModule));
        }

        private static double? CrossCheckVertical(bool[] bits, int width, int height, int startY, int centerX, int maxCount, int originalTotal)
        {
            if (centerX < 0 || centerX >= width) return null;
            int[] sc = new int[5];
            int y = startY;
            while (y >= 0 && bits[y * width + centerX]) { sc[2]++; y--; }
            if (y < 0) return null;
            while (y >= 0 && !bits[y * width + centerX] && sc[1] <= maxCount) { sc[1]++; y--; }
            if (y < 0 || sc[1] > maxCount) return null;
            while (y >= 0 && bits[y * width + centerX] && sc[0] <= maxCount) { sc[0]++; y--; }
            if (sc[0] > maxCount) return null;

            y = startY + 1;
            while (y < height && bits[y * width + centerX]) { sc[2]++; y++; }
            if (y == height) return null;
            while (y < height && !bits[y * width + centerX] && sc[3] <= maxCount) { sc[3]++; y++; }
            if (y == height || sc[3] > maxCount) return null;
            while (y < height && bits[y * width + centerX] && sc[4] <= maxCount) { sc[4]++; y++; }
            if (sc[4] > maxCount) return null;

            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            if (5 * Math.Abs(total - originalTotal) >= 2 * originalTotal) return null;
            return FoundPatternCross(sc) ? (y - sc[4] - sc[3] - sc[2] / 2.0) : null;
        }

        private static double? CrossCheckHorizontal(bool[] bits, int width, int height, int startX, int centerY, int maxCount, int originalTotal)
        {
            if (centerY < 0 || centerY >= height) return null;
            int row = centerY * width;
            int[] sc = new int[5];
            int x = startX;
            while (x >= 0 && bits[row + x]) { sc[2]++; x--; }
            if (x < 0) return null;
            while (x >= 0 && !bits[row + x] && sc[1] <= maxCount) { sc[1]++; x--; }
            if (x < 0 || sc[1] > maxCount) return null;
            while (x >= 0 && bits[row + x] && sc[0] <= maxCount) { sc[0]++; x--; }
            if (sc[0] > maxCount) return null;

            x = startX + 1;
            while (x < width && bits[row + x]) { sc[2]++; x++; }
            if (x == width) return null;
            while (x < width && !bits[row + x] && sc[3] <= maxCount) { sc[3]++; x++; }
            if (x == width || sc[3] > maxCount) return null;
            while (x < width && bits[row + x] && sc[4] <= maxCount) { sc[4]++; x++; }
            if (sc[4] > maxCount) return null;

            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            if (5 * Math.Abs(total - originalTotal) >= 2 * originalTotal) return null;
            return FoundPatternCross(sc) ? (x - sc[4] - sc[3] - sc[2] / 2.0) : null;
        }

        private static bool CrossCheckDiagonal(bool[] bits, int width, int height, int centerY, int centerX, double moduleSize)
        {
            int[] sc = new int[5];
            int i = 0;
            while (centerY - i >= 0 && centerX - i >= 0 && bits[(centerY - i) * width + (centerX - i)]) { sc[2]++; i++; }
            if (sc[2] == 0) return false;
            while (centerY - i >= 0 && centerX - i >= 0 && !bits[(centerY - i) * width + (centerX - i)]) { sc[1]++; i++; }
            if (sc[1] == 0) return false;
            while (centerY - i >= 0 && centerX - i >= 0 && bits[(centerY - i) * width + (centerX - i)]) { sc[0]++; i++; }
            if (sc[0] == 0) return false;

            i = 1;
            while (centerY + i < height && centerX + i < width && bits[(centerY + i) * width + (centerX + i)]) { sc[2]++; i++; }
            while (centerY + i < height && centerX + i < width && !bits[(centerY + i) * width + (centerX + i)]) { sc[3]++; i++; }
            if (sc[3] == 0) return false;
            while (centerY + i < height && centerX + i < width && bits[(centerY + i) * width + (centerX + i)]) { sc[4]++; i++; }
            if (sc[4] == 0) return false;

            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            double diagMod = total / 7.0;
            return diagMod >= moduleSize * 0.5 && diagMod <= moduleSize * 2.2 && FoundPatternCross(sc);
        }

        private static double? CrossCheckAlignmentVertical(bool[] bits, int width, int height, int startY, int centerX, int maxCount, double moduleSize)
        {
            if (centerX < 0 || centerX >= width) return null;
            int[] sc = new int[3];
            int y = startY;
            while (y >= 0 && bits[y * width + centerX]) { sc[1]++; y--; }
            if (y < 0) return null;
            while (y >= 0 && !bits[y * width + centerX] && sc[0] <= maxCount * 2) { sc[0]++; y--; }
            if (sc[0] == 0) return null;

            y = startY + 1;
            while (y < height && bits[y * width + centerX]) { sc[1]++; y++; }
            if (y == height) return null;
            while (y < height && !bits[y * width + centerX] && sc[2] <= maxCount * 2) { sc[2]++; y++; }
            if (sc[2] == 0) return null;

            return FoundAlignmentCross(sc, moduleSize) ? (y - sc[2] - sc[1] / 2.0) : null;
        }

        private static (QrFinderPattern TopLeft, QrFinderPattern TopRight, QrFinderPattern BottomLeft, double D1, double D2, double Hyp)
            OrderTriplet(QrFinderPattern p0, QrFinderPattern p1, QrFinderPattern p2)
        {
            double d01 = Distance(p0.X, p0.Y, p1.X, p1.Y);
            double d12 = Distance(p1.X, p1.Y, p2.X, p2.Y);
            double d02 = Distance(p0.X, p0.Y, p2.X, p2.Y);

            QrFinderPattern tl, a, b;
            double d1, d2, hyp;
            if (d12 >= d01 && d12 >= d02) { tl = p0; a = p1; b = p2; d1 = d01; d2 = d02; hyp = d12; }
            else if (d02 >= d01 && d02 >= d12) { tl = p1; a = p0; b = p2; d1 = d01; d2 = d12; hyp = d02; }
            else { tl = p2; a = p0; b = p1; d1 = d02; d2 = d12; hyp = d01; }

            // Dùng tích có hướng 2D để phân biệt TopRight (a) và BottomLeft (b) trong hệ tọa độ ảnh (y hướng xuống).
            // Vector (tl -> tr) x (tl -> bl) > 0 trong hệ tọa độ y hướng xuống!
            double cross = (a.X - tl.X) * (b.Y - tl.Y) - (a.Y - tl.Y) * (b.X - tl.X);
            if (cross < 0)
            {
                (a, b) = (b, a);
                (d1, d2) = (d2, d1);
            }

            return (tl, a, b, d1, d2, hyp);
        }

        private static double Distance(double x1, double y1, double x2, double y2)
        {
            double dx = x1 - x2;
            double dy = y1 - y2;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
