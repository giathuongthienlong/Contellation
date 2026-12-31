// Thêm mới: Lớp mặt tiền (Facade) bộ giải mã QR thuần C# (hỗ trợ đa ngưỡng nhị phân, xoay/phối cảnh và phiên bản 1-40).
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Bộ giải mã mã QR thuần .NET BCL dùng chung cho Android Camera2, Desktop và Unit Test.
    /// </summary>
    public sealed class QrCodeDecoder : In_QrDecoder
    {
        /// <inheritdoc />
        public En_QrDecodeResult? DecodeGrayscale(byte[] yPlane, int width, int height, int rowStride = 0)
        {
            if (yPlane == null || width < 21 || height < 21)
            {
                return null;
            }

            int stride = rowStride > 0 ? rowStride : width;
            if (yPlane.Length < (height - 1) * stride + width)
            {
                return null;
            }

            // Lượt 1: Nhị phân hóa thích nghi cục bộ Bradley-Roth (tốt cho ảnh camera có bóng đổ/ánh sáng không đều).
            bool[] adaptive = QrImageBinarizer.BinarizeAdaptive(yPlane, width, height, stride, windowFraction: 8, thresholdPercent: 0.88);
            En_QrDecodeResult? result = TryDecodeBinary(adaptive, width, height);
            if (result != null)
            {
                return result;
            }

            // Lượt 2: Nhị phân hóa toàn cục Otsu (tốt cho ảnh màn hình hoặc vùng mã QR có nền sáng đồng nhất).
            bool[] otsu = QrImageBinarizer.BinarizeOtsu(yPlane, width, height, stride);
            result = TryDecodeBinary(otsu, width, height);
            if (result != null)
            {
                return result;
            }

            // Lượt 3: Nhị phân hóa thích nghi cửa sổ nhỏ hơn (hỗ trợ ảnh chứa mã QR nhỏ trong khung hình lớn).
            bool[] adaptiveTight = QrImageBinarizer.BinarizeAdaptive(yPlane, width, height, stride, windowFraction: 16, thresholdPercent: 0.92);
            return TryDecodeBinary(adaptiveTight, width, height);
        }

        /// <inheritdoc />
        public En_QrDecodeResult? DecodeMatrix(bool[,] modules)
        {
            if (modules == null)
            {
                return null;
            }

            return QrBitMatrixDecoder.Decode(modules);
        }

        private static En_QrDecodeResult? TryDecodeBinary(bool[] bits, int width, int height)
        {
            List<QrFinderPattern> patterns = QrFinderDetector.FindPatterns(bits, width, height);
            if (patterns.Count < 3)
            {
                return null;
            }

            List<(QrFinderPattern TopLeft, QrFinderPattern TopRight, QrFinderPattern BottomLeft)> triplets =
                QrFinderDetector.SelectTriplets(patterns);

            foreach ((QrFinderPattern tl, QrFinderPattern tr, QrFinderPattern bl) in triplets)
            {
                int estDim = QrFinderDetector.EstimateDimension(tl, tr, bl);
                int[] candidateDims = { estDim, estDim - 4, estDim + 4 };

                foreach (int dim in candidateDims)
                {
                    if (dim < 21 || dim > 177 || ((dim - 17) % 4) != 0)
                    {
                        continue;
                    }

                    En_QrDecodeResult? decoded = TrySampleAndDecode(bits, width, height, tl, tr, bl, dim);
                    if (decoded != null)
                    {
                        return decoded;
                    }
                }
            }

            return null;
        }

        private static En_QrDecodeResult? TrySampleAndDecode(
            bool[] bits, int width, int height,
            QrFinderPattern tl, QrFinderPattern tr, QrFinderPattern bl, int dim)
        {
            double avgMod = (tl.ModuleSize + tr.ModuleSize + bl.ModuleSize) / 3.0;
            double bottomRightX = tr.X - tl.X + bl.X;
            double bottomRightY = tr.Y - tl.Y + bl.Y;

            // Với phiên bản >= 2, tìm mẫu căn chỉnh gần góc dưới phải (dim - 6.5, dim - 6.5) để hiệu chỉnh phối cảnh chính xác.
            if (dim >= 25)
            {
                double correctionToAlign = 1.0 - 3.0 / (dim - 7.0);
                double estAlignX = tl.X + correctionToAlign * (bottomRightX - tl.X);
                double estAlignY = tl.Y + correctionToAlign * (bottomRightY - tl.Y);
                double radius = Math.Max(avgMod * 10.0, 36.0);

                (double X, double Y)? align = QrFinderDetector.FindAlignmentPattern(
                    bits, width, height, estAlignX, estAlignY, avgMod, radius);

                if (align.HasValue)
                {
                    QrPerspectiveSampler samplerWithAlign = QrPerspectiveSampler.QuadrilateralToQuadrilateral(
                        3.5, 3.5,
                        dim - 3.5, 3.5,
                        dim - 6.5, dim - 6.5,
                        3.5, dim - 3.5,
                        tl.X, tl.Y,
                        tr.X, tr.Y,
                        align.Value.X, align.Value.Y,
                        bl.X, bl.Y);

                    bool[,] grid = samplerWithAlign.SampleGrid(bits, width, height, dim);
                    En_QrDecodeResult? res = QrBitMatrixDecoder.Decode(grid);
                    if (res != null)
                    {
                        return res;
                    }
                }
            }

            // Phép chiếu dự phòng dùng đỉnh thứ 4 ước lượng (dùng cho phiên bản 1 hoặc khi mẫu căn chỉnh bị mờ).
            QrPerspectiveSampler affineSampler = QrPerspectiveSampler.QuadrilateralToQuadrilateral(
                3.5, 3.5,
                dim - 3.5, 3.5,
                dim - 3.5, dim - 3.5,
                3.5, dim - 3.5,
                tl.X, tl.Y,
                tr.X, tr.Y,
                bottomRightX, bottomRightY,
                bl.X, bl.Y);

            bool[,] fallbackGrid = affineSampler.SampleGrid(bits, width, height, dim);
            return QrBitMatrixDecoder.Decode(fallbackGrid);
        }
    }
}
