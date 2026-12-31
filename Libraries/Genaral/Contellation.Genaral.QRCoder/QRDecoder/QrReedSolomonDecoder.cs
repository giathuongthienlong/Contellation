// Thêm mới: Bộ giải mã sửa lỗi Reed-Solomon trên trường hữu hạn GF(256) (đa thức nguyên thủy 0x11D) theo chuẩn ISO/IEC 18004.
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Giải mã và sửa lỗi codeword Reed-Solomon dùng thuật toán Berlekamp-Massey, tìm kiếm Chien và công thức Forney.
    /// </summary>
    internal static class QrReedSolomonDecoder
    {
        private const int Primitive = 0x11D;
        private static readonly int[] ExpTable = new int[512];
        private static readonly int[] LogTable = new int[256];

        static QrReedSolomonDecoder()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                ExpTable[i] = x;
                LogTable[x] = i;
                x <<= 1;
                if ((x & 0x100) != 0)
                {
                    x ^= Primitive;
                }
            }

            for (int i = 255; i < 512; i++)
            {
                ExpTable[i] = ExpTable[i - 255];
            }
        }

        private static int GfMul(int a, int b)
            => (a == 0 || b == 0) ? 0 : ExpTable[LogTable[a] + LogTable[b]];

        private static int GfInv(int a)
            => a == 0 ? throw new ArithmeticException("Không có nghịch đảo của 0 trong GF(256).") : ExpTable[255 - LogTable[a]];

        /// <summary>
        /// Kiểm tra và sửa lỗi trực tiếp trên mảng <paramref name="received"/> (gồm data + <paramref name="ecCount"/> byte ECC).
        /// </summary>
        /// <returns>Số lỗi đã sửa (&gt;= 0) nếu thành công; <c>-1</c> nếu vượt quá khả năng sửa lỗi.</returns>
        public static int Decode(byte[] received, int ecCount)
        {
            int n = received.Length;
            int[] syndromes = new int[ecCount];
            bool hasError = false;

            for (int i = 0; i < ecCount; i++)
            {
                int eval = 0;
                int root = ExpTable[i];
                for (int j = 0; j < n; j++)
                {
                    eval = GfMul(eval, root) ^ received[j];
                }

                syndromes[i] = eval;
                if (eval != 0)
                {
                    hasError = true;
                }
            }

            if (!hasError)
            {
                return 0;
            }

            // Thuật toán Berlekamp-Massey tìm đa thức định vị lỗi Lambda(x).
            int[] c = new int[ecCount + 1];
            int[] b = new int[ecCount + 1];
            c[0] = 1;
            b[0] = 1;
            int l = 0;
            int m = 1;
            int bb = 1;

            for (int step = 0; step < ecCount; step++)
            {
                int d = syndromes[step];
                for (int i = 1; i <= l; i++)
                {
                    d ^= GfMul(c[i], syndromes[step - i]);
                }

                if (d == 0)
                {
                    m++;
                }
                else
                {
                    int[] t = (int[])c.Clone();
                    int coef = GfMul(d, GfInv(bb));
                    for (int i = 0; i <= ecCount - m; i++)
                    {
                        c[i + m] ^= GfMul(coef, b[i]);
                    }

                    if (2 * l <= step)
                    {
                        l = step + 1 - l;
                        b = t;
                        bb = d;
                        m = 1;
                    }
                    else
                    {
                        m++;
                    }
                }
            }

            if (l == 0 || l > ecCount / 2)
            {
                return -1;
            }

            // Tìm kiếm Chien: tìm các vị trí lỗi X_k^-1 là nghiệm của Lambda(x).
            int[] errorPositions = new int[l];
            int[] errorLocInv = new int[l];
            int found = 0;

            for (int i = 1; i < 256 && found < l; i++)
            {
                int eval = 0;
                int xPow = 1;
                for (int j = 0; j <= l; j++)
                {
                    eval ^= GfMul(c[j], xPow);
                    xPow = GfMul(xPow, i);
                }

                if (eval == 0)
                {
                    int loc = GfInv(i);
                    int pos = n - 1 - LogTable[loc];
                    if (pos < 0 || pos >= n)
                    {
                        return -1;
                    }

                    errorPositions[found] = pos;
                    errorLocInv[found] = i;
                    found++;
                }
            }

            if (found != l)
            {
                return -1;
            }

            // Tính đa thức đánh giá lỗi Omega(x) = S(x) * Lambda(x) mod x^ecCount.
            int[] omega = new int[ecCount];
            for (int i = 0; i < ecCount; i++)
            {
                int val = 0;
                for (int j = 0; j <= Math.Min(i, l); j++)
                {
                    val ^= GfMul(syndromes[i - j], c[j]);
                }

                omega[i] = val;
            }

            // Công thức Forney tính giá trị sai lệch tại từng vị trí lỗi (với gốc khởi đầu fcr = 0 => b = 0).
            for (int k = 0; k < l; k++)
            {
                int xiInv = errorLocInv[k];
                int xi = GfInv(xiInv);

                int num = 0;
                int xPow = 1;
                for (int j = 0; j < ecCount; j++)
                {
                    num ^= GfMul(omega[j], xPow);
                    xPow = GfMul(xPow, xiInv);
                }

                // Đạo hàm hình thức Lambda'(xiInv): chỉ giữ các số hạng bậc lẻ.
                int den = 0;
                int xSq = GfMul(xiInv, xiInv);
                int oddPow = 1;
                for (int j = 1; j <= l; j += 2)
                {
                    den ^= GfMul(c[j], oddPow);
                    oddPow = GfMul(oddPow, xSq);
                }

                if (den == 0)
                {
                    return -1;
                }

                int magnitude = GfMul(num, GfInv(den));
                // Với fcr = 0 trong chuẩn QR, e_k = X_k * Omega(X_k^-1) / Lambda'(X_k^-1) nhưng Lambda'(x) ở trên đã chia bớt xiInv -> rút gọn đúng thành xi * num / den?
                // Kiểm chứng: Lambda(x) = prod(1 - X_j * x), Lambda'(X_k^-1) = -X_k * prod_{j!=k}(1 - X_j * X_k^-1).
                // Với S(x) = sum_{i=0}^{t-1} S_i x^i (S_i = sum e_k X_k^i), Omega(X_k^-1) = e_k * prod_{j!=k}(1 - X_j * X_k^-1) = e_k * Lambda'(X_k^-1) / X_k.
                // Do đó e_k = X_k * Omega(X_k^-1) / Lambda'(X_k^-1).
                // Ở vòng lặp trên: den = sum_{j lẻ} c[j] * (xiInv)^(j-1) = Lambda'(xiInv) chính xác!
                // Vậy e_k = GfMul(xi, GfMul(num, GfInv(den)))!
                int err = GfMul(xi, magnitude);
                received[errorPositions[k]] ^= (byte)err;
            }

            // Hậu kiểm: mọi syndrome phải bằng 0 sau khi sửa.
            for (int i = 0; i < ecCount; i++)
            {
                int eval = 0;
                int root = ExpTable[i];
                for (int j = 0; j < n; j++)
                {
                    eval = GfMul(eval, root) ^ received[j];
                }

                if (eval != 0)
                {
                    return -1;
                }
            }

            return l;
        }
    }
}
