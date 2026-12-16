using Contellation.Custom.Interfaces.Control;
using System.Globalization;
using System.Security.Cryptography;
using System.Windows.Shapes;

namespace Contellation.Custom.Controls.Gravatars
{

    public class GravatarGenerator : In_Gravatar
    {
        private const int RenderDataMaxLength = 15;

        public object GetGravatar(string id)
        {
            // Sửa: id null → Encoding.GetBytes ném ArgumentNullException (Gravatar gọi khi Id bị xoá) → coi như chuỗi rỗng.
            var hashcode = GetHashCode(id ?? string.Empty);
            var renderData = GetRenderData(hashcode);
            var renderBrush = GetRenderBrush(hashcode);
            var geometryGroup = new GeometryGroup();

            void AddRec(int i, int j, bool hidden = false)
            {
                var rec = new RectangleGeometry(new Rect(new Point(i, j), hidden ? new Size() : new Size(1, 1)));
                geometryGroup.Children.Add(rec);
            }

            var index = 0;
            for (var i = 0; i < 2; i++) { for (var j = 0; j < 5; j++, index++) { AddRec(i, j, renderData[index] == 0); } }

            for (var j = 0; j < 5; j++, index++) { AddRec(2, j, renderData[index] == 0); }

            index -= 10;
            for (var i = 3; i < 5; i++)
            {
                for (var j = 0; j < 5; j++, index++) { AddRec(i, j, renderData[index] == 0); }
                index -= 10;
            }

            var path = new Path
            {
                Data = geometryGroup,
                Fill = renderBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Stretch = Stretch.Uniform
            };

            RenderOptions.SetEdgeMode(path, EdgeMode.Aliased);

            return path;
        }

        // Sửa: (1) MD5.Create() không Dispose → rò handle mật mã mỗi lần vẽ; dùng MD5.HashData (tĩnh, không cần giải phóng).
        // (2) Encoding.ASCII biến mọi ký tự tiếng Việt/Unicode thành '?' → "Lê An" và "Lý An" ra cùng một hình. Dùng UTF-8.
        //     Lưu ý: id có ký tự ngoài ASCII sẽ ra hình khác trước (id thuần ASCII giữ nguyên hình vì UTF-8 trùng ASCII).
        private string GetHashCode(string id) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(id)));

        /// <summary>Màu đặc trưng (ổn định) của một chuỗi – cùng màu với identicon; ui:Gravatar dùng làm nền chữ viết tắt.</summary>
        // Thêm: dùng chung thuật toán màu của identicon để chữ viết tắt và identicon của cùng một người có cùng màu.
        public static Color GetColor(string id)
        {
            var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(id ?? string.Empty)));
            var v = (double)int.Parse(hash.Substring(hash.Length - 7), NumberStyles.HexNumber);
            return Hsl2RgbStatic(v / 0xfffffff);
        }

        private int[] GetRenderData(string hashcode)
        {
            var arr = new int[RenderDataMaxLength];
            for (var i = 0; i < RenderDataMaxLength; i++)
            {
                var c = hashcode[i];
                var v = (int)c;
                arr[i] = v % 2;
            }

            return arr;
        }

        private Brush GetRenderBrush(string hashcode)
        {
            var v = (double)int.Parse(hashcode.Substring(hashcode.Length - 7), NumberStyles.HexNumber);
            var scale = v / 0xfffffff;
            var color = Hsl2Rgb(scale);
            // Thêm Freeze: brush không bao giờ đổi → đóng băng để WPF không theo dõi thay đổi và dùng được giữa các luồng.
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        //adapted from https://github.com/stewartlord/identicon.js/blob/4fad7cafec1b7a4d896015e084e861625ef5d64f/identicon.js#L110
        private Color Hsl2Rgb(double h, double s = 0.7, double b = 0.5) => Hsl2RgbStatic(h, s, b);

        // Tách bản tĩnh để GetColor (tĩnh) dùng lại cùng công thức màu.
        private static Color Hsl2RgbStatic(double h, double s = 0.7, double b = 0.5)
        {
            h *= 6;
            var arr = new[]
            {
                b += s *= b < .5 ? b : 1 - b,
                b - h % 1 * s * 2,
                b -= s *= 2,
                b,
                b + h % 1 * s,
                b + s
            };

            var hValue = (int)Math.Floor(h);

            return Color.FromRgb((byte)(arr[hValue % 6] * 255), (byte)(arr[(hValue | 16) % 6] * 255), (byte)(arr[(hValue | 8) % 6] * 255));
        }
    }
}
