// Thêm mới: Giao diện bộ giải mã mã QR đa nền tảng thuần .NET BCL, không phụ thuộc thư viện ngoài.
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Giao diện giải mã mã QR từ ảnh mức xám (kênh Y của YUV_420_888) hoặc ma trận module nhị phân.
    /// </summary>
    public interface In_QrDecoder
    {
        /// <summary>
        /// Giải mã mã QR từ dữ liệu ảnh mức xám 8-bit (kênh Y của khung hình camera hoặc ảnh chuyển xám).
        /// </summary>
        /// <param name="yPlane">Mảng byte mức xám (0 = đen, 255 = trắng).</param>
        /// <param name="width">Chiều rộng ảnh (pixel).</param>
        /// <param name="height">Chiều cao ảnh (pixel).</param>
        /// <param name="rowStride">Số byte mỗi dòng (nếu &lt;= 0 sẽ dùng <paramref name="width"/>).</param>
        /// <returns>Kết quả giải mã nếu tìm thấy mã QR hợp lệ, ngược lại trả <c>null</c>.</returns>
        En_QrDecodeResult? DecodeGrayscale(byte[] yPlane, int width, int height, int rowStride = 0);

        /// <summary>
        /// Giải mã trực tiếp từ ma trận module nhị phân (<c>true</c> = ô tối, <c>false</c> = ô sáng).
        /// </summary>
        En_QrDecodeResult? DecodeMatrix(bool[,] modules);
    }
}
