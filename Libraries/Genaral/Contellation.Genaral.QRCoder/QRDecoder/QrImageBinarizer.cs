// Thêm mới: Bộ nhị phân hóa ảnh mức xám (ngưỡng thích nghi Bradley-Roth bằng ảnh tích phân và ngưỡng toàn cục Otsu).
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Chuyển đổi ảnh mức xám 8-bit (Y-plane) sang ảnh nhị phân (<c>true</c> = tối, <c>false</c> = sáng)
    /// phục vụ nhận diện mẫu định vị mã QR dưới điều kiện ánh sáng không đều.
    /// </summary>
    internal static class QrImageBinarizer
    {
        /// <summary>
        /// Nhị phân hóa thích nghi cục bộ theo thuật toán Bradley-Roth dùng ảnh tích phân O(W*H).
        /// </summary>
        public static bool[] BinarizeAdaptive(byte[] yPlane, int width, int height, int rowStride, int windowFraction = 8, double thresholdPercent = 0.88)
        {
            int stride = rowStride > 0 ? rowStride : width;
            long[] integral = new long[(width + 1) * (height + 1)];
            int iw = width + 1;

            for (int y = 0; y < height; y++)
            {
                long rowSum = 0;
                int srcRow = y * stride;
                int dstRow = (y + 1) * iw;
                int prevRow = y * iw;

                for (int x = 0; x < width; x++)
                {
                    rowSum += yPlane[srcRow + x];
                    integral[dstRow + x + 1] = integral[prevRow + x + 1] + rowSum;
                }
            }

            int radius = Math.Max(8, Math.Min(width, height) / Math.Max(4, windowFraction * 2));
            bool[] bits = new bool[width * height];

            for (int y = 0; y < height; y++)
            {
                int y0 = Math.Max(0, y - radius);
                int y1 = Math.Min(height - 1, y + radius);
                int srcRow = y * stride;
                int outRow = y * width;
                int r0 = y0 * iw;
                int r1 = (y1 + 1) * iw;

                for (int x = 0; x < width; x++)
                {
                    int x0 = Math.Max(0, x - radius);
                    int x1 = Math.Min(width - 1, x + radius);
                    int count = (x1 - x0 + 1) * (y1 - y0 + 1);

                    long sum = integral[r1 + x1 + 1] - integral[r0 + x1 + 1] - integral[r1 + x0] + integral[r0 + x0];
                    int pixel = yPlane[srcRow + x];
                    // Ô được coi là tối nếu nhỏ hơn tỷ lệ trung bình vùng lân cận và đủ độ tương phản.
                    bits[outRow + x] = pixel * (double)count < sum * thresholdPercent;
                }
            }

            return bits;
        }

        /// <summary>
        /// Nhị phân hóa toàn cục theo phương pháp Otsu (hiệu quả với ảnh màn hình hoặc ảnh có độ tương phản cao).
        /// </summary>
        public static bool[] BinarizeOtsu(byte[] yPlane, int width, int height, int rowStride)
        {
            int stride = rowStride > 0 ? rowStride : width;
            int[] hist = new int[256];
            int total = width * height;

            for (int y = 0; y < height; y++)
            {
                int srcRow = y * stride;
                for (int x = 0; x < width; x++)
                {
                    hist[yPlane[srcRow + x]]++;
                }
            }

            double sum = 0;
            for (int i = 0; i < 256; i++)
            {
                sum += i * (double)hist[i];
            }

            double sumB = 0;
            int wB = 0;
            double maxVar = -1;
            int threshold = 128;

            for (int t = 0; t < 256; t++)
            {
                wB += hist[t];
                if (wB == 0)
                {
                    continue;
                }

                int wF = total - wB;
                if (wF == 0)
                {
                    break;
                }

                sumB += t * (double)hist[t];
                double mB = sumB / wB;
                double mF = (sum - sumB) / wF;
                double between = (double)wB * wF * (mB - mF) * (mB - mF);
                if (between > maxVar)
                {
                    maxVar = between;
                    threshold = t;
                }
            }

            bool[] bits = new bool[total];
            for (int y = 0; y < height; y++)
            {
                int srcRow = y * stride;
                int outRow = y * width;
                for (int x = 0; x < width; x++)
                {
                    bits[outRow + x] = yPlane[srcRow + x] <= threshold;
                }
            }

            return bits;
        }
    }
}
