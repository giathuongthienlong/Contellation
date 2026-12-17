using Contellation.Custom.Enums.Control;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace Contellation.Custom.Themes
{
    /// <summary>
    /// Bộ màu tuỳ biến có thể lưu/chia sẻ: chế độ chủ đề (tuỳ chọn) + danh sách khoá màu → mã màu <c>#AARRGGBB</c>.
    /// Dùng với <see cref="ThemeManager.ExportColorScheme"/> và <see cref="ThemeManager.ApplyColorScheme"/>.
    /// </summary>
    /// <remarks>
    /// Thêm (pt56u): yêu cầu "Custom Color" cho người dùng tự đổi màu giao diện và lưu lại.
    /// Chọn JSON (System.Text.Json có sẵn trong .NET 6, không thêm thư viện ngoài) thay vì helper XML Config trong
    /// Contellation.Genaral vì thư viện WPF không tham chiếu project đó; JSON cũng dễ đọc/sửa tay.
    /// Ví dụ nội dung:
    /// <code>
    /// {
    ///   "Name": "Xanh công ty",
    ///   "Mode": "FollowWindows",
    ///   "Colors": { "C_Accent": "#FF0078D4", "C_WindowBackground": "#FFF7F9FC" }
    /// }
    /// </code>
    /// </remarks>
    public sealed class ColorScheme
    {
        // Một bộ tuỳ chọn dùng chung: enum ghi dạng chữ ("Dark") cho dễ đọc, JSON thụt dòng, bỏ qua thuộc tính null.
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() },
        };

        /// <summary>Tên hiển thị của bộ màu (tuỳ chọn).</summary>
        public string? Name { get; set; }

        /// <summary>Chế độ chủ đề đi kèm (tuỳ chọn). <c>null</c> = giữ chế độ đang dùng khi áp dụng.</summary>
        public ThemeMode? Mode { get; set; }

        /// <summary>
        /// Khoá màu (tên gốc trong <see cref="ColorKeys"/>, ví dụ <c>"C_Accent"</c>) → mã màu dạng <c>#AARRGGBB</c>, <c>#RRGGBB</c> hoặc tên màu WPF.
        /// </summary>
        public Dictionary<string, string> Colors { get; set; } = new(StringComparer.Ordinal);

        /// <summary>Đặt màu cho một khoá (tên gốc, khoá có hậu tố hoặc khoá cũ đều được, sẽ lưu theo tên gốc).</summary>
        public ColorScheme SetColor(string key, Color color)
        {
            Colors[ColorKeys.Normalize(key)] = ToHex(color);
            return this;
        }

        /// <summary>Lấy màu của một khoá nếu bộ màu có đặt.</summary>
        public bool TryGetColor(string key, out Color color)
        {
            color = default;
            if (!Colors.TryGetValue(ColorKeys.Normalize(key), out string? text)) { return false; }
            color = ParseColor(text);
            return true;
        }

        /// <summary>Chuyển thành chuỗi JSON.</summary>
        public string ToJson() => JsonSerializer.Serialize(this, _jsonOptions);

        /// <summary>Đọc từ chuỗi JSON.</summary>
        /// <exception cref="JsonException">JSON sai định dạng.</exception>
        public static ColorScheme FromJson(string json)
        {
            if (json is null) { throw new ArgumentNullException(nameof(json)); }
            ColorScheme scheme = JsonSerializer.Deserialize<ColorScheme>(json, _jsonOptions) ?? new ColorScheme();
            // JSON không giữ comparer của Dictionary; tạo lại để tra khoá phân biệt hoa thường đúng như ColorKeys.
            scheme.Colors = new Dictionary<string, string>(scheme.Colors ?? new Dictionary<string, string>(), StringComparer.Ordinal);
            return scheme;
        }

        /// <summary>Ghi ra file JSON (UTF-8).</summary>
        public void Save(string path) => File.WriteAllText(path, ToJson());

        /// <summary>Đọc từ file JSON.</summary>
        public static ColorScheme Load(string path) => FromJson(File.ReadAllText(path));

        /// <summary>Mã màu dạng <c>#AARRGGBB</c>.</summary>
        public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

        /// <summary>Đọc mã màu (<c>#AARRGGBB</c>, <c>#RRGGBB</c>, <c>#ARGB</c>, <c>#RGB</c> hoặc tên màu WPF như <c>"SteelBlue"</c>).</summary>
        /// <exception cref="ArgumentException">Chuỗi không phải màu hợp lệ.</exception>
        public static Color ParseColor(string text)
        {
            try
            {
                if (ColorConverter.ConvertFromString(text) is Color color) { return color; }
            }
            catch (FormatException) { }
            catch (NotSupportedException) { }

            throw new ArgumentException($"'{text}' không phải mã màu hợp lệ (ví dụ #FF0078D4).", nameof(text));
        }
    }
}
