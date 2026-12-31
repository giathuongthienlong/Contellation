// Thêm mới: DTO kết quả giải mã mã QR thuần C# (phiên bản 1-40, mức sửa lỗi, mẫu mặt nạ và chuỗi nội dung).
using Contellation.Genaral.Enums.QRCoder;

namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Kết quả giải mã thành công một mã QR theo chuẩn ISO/IEC 18004.
    /// </summary>
    public sealed class En_QrDecodeResult
    {
        /// <summary>Nội dung văn bản đã giải mã (UTF-8 / Numeric / Alphanumeric / Kanji).</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Phiên bản mã QR (1 đến 40).</summary>
        public int Version { get; set; }

        /// <summary>Mức sửa lỗi Reed-Solomon (L, M, Q hoặc H).</summary>
        public ECCLevel ErrorCorrectionLevel { get; set; }

        /// <summary>Chỉ số mẫu mặt nạ dữ liệu (0 đến 7).</summary>
        public int MaskPattern { get; set; }

        /// <summary>Số byte lỗi đã được bộ sửa lỗi Reed-Solomon phục hồi.</summary>
        public int CorrectedErrors { get; set; }

        /// <summary>Mảng byte dữ liệu thô sau khi giải mã các phân đoạn.</summary>
        public byte[] RawBytes { get; set; } = Array.Empty<byte>();
    }
}
