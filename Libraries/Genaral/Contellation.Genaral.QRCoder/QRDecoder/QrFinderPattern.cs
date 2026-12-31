// Thêm mới: Cấu trúc lưu tọa độ tâm và kích thước module ước lượng của một mẫu định vị QR (1:1:3:1:1).
namespace Contellation.Genaral.QRCoder.QRDecoder
{
    /// <summary>
    /// Mẫu định vị hình vuông 7x7 tìm được trong ảnh nhị phân.
    /// </summary>
    internal sealed class QrFinderPattern
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double ModuleSize { get; set; }
        public int Count { get; set; }

        public QrFinderPattern(double x, double y, double moduleSize, int count = 1)
        {
            X = x;
            Y = y;
            ModuleSize = moduleSize;
            Count = count;
        }

        public void Merge(double x, double y, double moduleSize)
        {
            int newCount = Count + 1;
            X = (Count * X + x) / newCount;
            Y = (Count * Y + y) / newCount;
            ModuleSize = (Count * ModuleSize + moduleSize) / newCount;
            Count = newCount;
        }
    }
}
