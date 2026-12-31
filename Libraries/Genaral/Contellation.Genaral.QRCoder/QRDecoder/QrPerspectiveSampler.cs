// Thêm mới: Phép biến đổi phối cảnh 3x3 (homography) và lấy mẫu lưới module N x N từ ảnh nhị phân.
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Tính ma trận phối cảnh 3x3 ánh xạ từ tọa độ module (u, v) sang tọa độ pixel (x, y) và lấy mẫu lưới QR.
    /// </summary>
    internal sealed class QrPerspectiveSampler
    {
        private readonly double _a11, _a12, _a13;
        private readonly double _a21, _a22, _a23;
        private readonly double _a31, _a32, _a33;

        private QrPerspectiveSampler(
            double a11, double a21, double a31,
            double a12, double a22, double a32,
            double a13, double a23, double a33)
        {
            _a11 = a11; _a12 = a12; _a13 = a13;
            _a21 = a21; _a22 = a22; _a23 = a23;
            _a31 = a31; _a32 = a32; _a33 = a33;
        }

        /// <summary>
        /// Dựng phép biến đổi phối cảnh ánh xạ tứ giác nguồn (u0..u3) sang tứ giác đích (x0..x3).
        /// </summary>
        public static QrPerspectiveSampler QuadrilateralToQuadrilateral(
            double u0, double v0, double u1, double v1, double u2, double v2, double u3, double v3,
            double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3)
        {
            QrPerspectiveSampler qToS = QuadrilateralToSquare(u0, v0, u1, v1, u2, v2, u3, v3);
            QrPerspectiveSampler sToQ = SquareToQuadrilateral(x0, y0, x1, y1, x2, y2, x3, y3);
            return sToQ.Times(qToS);
        }

        private static QrPerspectiveSampler SquareToQuadrilateral(
            double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3)
        {
            double dx3 = x0 - x1 + x2 - x3;
            double dy3 = y0 - y1 + y2 - y3;
            if (Math.Abs(dx3) < 1e-9 && Math.Abs(dy3) < 1e-9)
            {
                return new QrPerspectiveSampler(
                    x1 - x0, x2 - x1, x0,
                    y1 - y0, y2 - y1, y0,
                    0, 0, 1);
            }

            double dx1 = x1 - x2;
            double dx2 = x3 - x2;
            double dy1 = y1 - y2;
            double dy2 = y3 - y2;
            double denominator = dx1 * dy2 - dx2 * dy1;
            if (Math.Abs(denominator) < 1e-9)
            {
                denominator = 1e-9;
            }

            double a13 = (dx3 * dy2 - dx2 * dy3) / denominator;
            double a23 = (dx1 * dy3 - dx3 * dy1) / denominator;
            return new QrPerspectiveSampler(
                x1 - x0 + a13 * x1, x3 - x0 + a23 * x3, x0,
                y1 - y0 + a13 * y1, y3 - y0 + a23 * y3, y0,
                a13, a23, 1);
        }

        private static QrPerspectiveSampler QuadrilateralToSquare(
            double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3)
            => SquareToQuadrilateral(x0, y0, x1, y1, x2, y2, x3, y3).BuildAdjoint();

        private QrPerspectiveSampler BuildAdjoint()
        {
            return new QrPerspectiveSampler(
                _a22 * _a33 - _a23 * _a32,
                _a23 * _a31 - _a21 * _a33,
                _a21 * _a32 - _a22 * _a31,
                _a13 * _a32 - _a12 * _a33,
                _a11 * _a33 - _a13 * _a31,
                _a12 * _a31 - _a11 * _a32,
                _a12 * _a23 - _a13 * _a22,
                _a13 * _a21 - _a11 * _a23,
                _a11 * _a22 - _a12 * _a21);
        }

        private QrPerspectiveSampler Times(QrPerspectiveSampler other)
        {
            return new QrPerspectiveSampler(
                _a11 * other._a11 + _a21 * other._a12 + _a31 * other._a13,
                _a11 * other._a21 + _a21 * other._a22 + _a31 * other._a23,
                _a11 * other._a31 + _a21 * other._a32 + _a31 * other._a33,
                _a12 * other._a11 + _a22 * other._a12 + _a32 * other._a13,
                _a12 * other._a21 + _a22 * other._a22 + _a32 * other._a23,
                _a12 * other._a31 + _a22 * other._a32 + _a32 * other._a33,
                _a13 * other._a11 + _a23 * other._a12 + _a33 * other._a13,
                _a13 * other._a21 + _a23 * other._a22 + _a33 * other._a23,
                _a13 * other._a31 + _a23 * other._a32 + _a33 * other._a33);
        }

        /// <summary>Biến đổi một điểm tọa độ module (u, v) sang tọa độ pixel (x, y).</summary>
        public void Transform(double u, double v, out double x, out double y)
        {
            double denom = _a13 * u + _a23 * v + _a33;
            x = (_a11 * u + _a21 * v + _a31) / denom;
            y = (_a12 * u + _a22 * v + _a32) / denom;
        }

        /// <summary>Lấy mẫu lưới module dimension x dimension từ ảnh nhị phân.</summary>
        public bool[,] SampleGrid(bool[] bits, int width, int height, int dimension)
        {
            bool[,] matrix = new bool[dimension, dimension];
            for (int y = 0; y < dimension; y++)
            {
                double v = y + 0.5;
                for (int x = 0; x < dimension; x++)
                {
                    Transform(x + 0.5, v, out double px, out double py);
                    int ix = (int)Math.Round(px);
                    int iy = (int)Math.Round(py);
                    if (ix >= 0 && ix < width && iy >= 0 && iy < height)
                    {
                        matrix[y, x] = bits[iy * width + ix];
                    }
                }
            }

            return matrix;
        }
    }
}
