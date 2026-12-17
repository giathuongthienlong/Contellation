using Contellation.Custom.Enums.Control;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;

namespace Contellation.Custom.Themes
{
    // Thêm (pt56u): phần "Custom Color" của ThemeManager - người dùng tự đổi màu giao diện lúc chạy.
    // Cách làm: giữ danh sách màu người dùng đặt, dựng một ResourceDictionary riêng chứa các khoá đó (kèm khoá suy ra và khoá cũ alias)
    // rồi merge vào CUỐI tài nguyên (sau dictionary chủ đề) nên thắng bảng màu chủ đề. Mỗi lần đổi chủ đề, ApplyCore dựng lại dictionary này
    // nên màu tuỳ biến được giữ qua mọi lần đổi Light/Dark/HighContrast/FollowWindows.
    public static partial class ThemeManager
    {
        // Màu người dùng đặt TRỰC TIẾP, theo tên gốc (ColorKeys), ví dụ "C_Accent" → #FF0078D4.
        private static readonly Dictionary<string, Color> _customColors = new(StringComparer.Ordinal);

        /// <summary>
        /// Xảy ra sau khi màu tuỳ biến thay đổi (<see cref="SetColor"/>, <see cref="ResetColor"/>, <see cref="ResetAllColors"/>,
        /// <see cref="ApplyColorScheme"/>).
        /// </summary>
        public static event EventHandler? ColorsChanged;

        /// <summary>
        /// Bản sao các màu người dùng đã đặt (tên gốc → màu). Không gồm màu suy ra tự động.
        /// </summary>
        public static IReadOnlyDictionary<string, Color> CustomColors => new ReadOnlyDictionary<string, Color>(new Dictionary<string, Color>(_customColors, StringComparer.Ordinal));

        /// <summary>
        /// Đặt màu cho một khoá của bảng màu chuẩn. Giữ nguyên khi đổi chủ đề cho đến khi <see cref="ResetColor"/>/<see cref="ResetAllColors"/>.
        /// </summary>
        /// <param name="key">
        /// Tên gốc (<see cref="ColorKeys"/>, ví dụ <c>ColorKeys.Accent</c> = <c>"C_Accent"</c>), khoá có hậu tố
        /// (<c>"C_AccentBrush"</c>, <c>"C_AccentColor"</c>) hoặc khoá cũ (<c>"AccentBrush"</c>, <c>"Col_FFFFFF"</c> - được dịch sang khoá mới).
        /// </param>
        /// <param name="color">Màu mới. Khoá <c>C_</c> nên dùng màu đặc (alpha FF); khoá <c>Col_</c> là màu pha nên thường có alpha.</param>
        /// <remarks>
        /// Đặt màu gốc thì các màu phụ thuộc được suy ra tự động (trừ khi chính chúng cũng được đặt):
        /// <list type="bullet">
        /// <item><c>C_Accent</c> → <c>C_AccentHover</c>, <c>C_AccentPressed</c>, <c>C_AccentLight</c>, <c>C_AccentDark</c>, <c>C_TextOnAccent</c>, <c>Col_AccentSubtle</c>, <c>Col_AccentMedium</c>;</item>
        /// <item><c>C_Success</c>/<c>C_Info</c>/<c>C_Warning</c>/<c>C_Error</c> → <c>Col_*Subtle</c> tương ứng;</item>
        /// <item><c>C_SelectionBackground</c> → <c>Col_SelectionHighlight</c>.</item>
        /// </list>
        /// </remarks>
        /// <exception cref="ArgumentException">Khoá không thuộc bảng màu.</exception>
        public static void SetColor(string key, Color color)
        {
            string baseKey = RequireKnownKey(key);
            RunOnUi(() =>
            {
                _customColors[baseKey] = color;
                RefreshCustomColors();
            });
        }

        /// <summary>
        /// Đặt màu nhấn; các biến thể hover/pressed/sáng/tối, màu chữ trên nền nhấn và màu pha được suy ra tự động.
        /// Tương đương <c>SetColor(ColorKeys.Accent, color)</c>.
        /// </summary>
        public static void SetAccentColor(Color color) => SetColor(ColorKeys.Accent, color);

        /// <summary>
        /// Bỏ màu tuỳ biến của một khoá (quay về màu của chủ đề). Trả về <c>false</c> nếu khoá chưa được đặt.
        /// </summary>
        /// <exception cref="ArgumentException">Khoá không thuộc bảng màu.</exception>
        public static bool ResetColor(string key)
        {
            string baseKey = RequireKnownKey(key);
            bool isRemoved = false;
            RunOnUi(() =>
            {
                isRemoved = _customColors.Remove(baseKey);
                if (isRemoved) { RefreshCustomColors(); }
            });
            return isRemoved;
        }

        /// <summary>
        /// Bỏ toàn bộ màu tuỳ biến (quay về bảng màu của chủ đề hiện tại).
        /// </summary>
        public static void ResetAllColors()
        {
            RunOnUi(() =>
            {
                if (_customColors.Count == 0) { return; }
                _customColors.Clear();
                RefreshCustomColors();
            });
        }

        /// <summary>
        /// Màu đang hiển thị của một khoá (đã tính màu tuỳ biến và chủ đề hiện tại), hoặc <c>null</c> nếu chưa nạp tài nguyên.
        /// </summary>
        public static Color? GetColor(string key)
        {
            string colorKey = ColorKeys.ColorKey(RequireKnownKey(key));
            object? value = (_targetResources ?? Application.Current?.Resources)?[colorKey]
                         ?? Application.Current?.TryFindResource(colorKey);
            return value is Color color ? color : null;
        }

        /// <summary>
        /// Xuất màu tuỳ biến hiện tại (và chế độ chủ đề) thành <see cref="ColorScheme"/> để lưu/chia sẻ.
        /// </summary>
        public static ColorScheme ExportColorScheme(string? name = null)
        {
            var scheme = new ColorScheme { Name = name, Mode = CurrentMode };
            foreach (KeyValuePair<string, Color> pair in _customColors) { scheme.SetColor(pair.Key, pair.Value); }
            return scheme;
        }

        /// <summary>
        /// Áp dụng một <see cref="ColorScheme"/>: thay toàn bộ màu tuỳ biến bằng màu trong scheme và,
        /// nếu <paramref name="applyMode"/> = <c>true</c> và scheme có <see cref="ColorScheme.Mode"/>, đổi luôn chế độ chủ đề.
        /// </summary>
        /// <exception cref="ArgumentException">Scheme chứa khoá không thuộc bảng màu hoặc màu sai định dạng.</exception>
        public static void ApplyColorScheme(ColorScheme scheme, bool applyMode = true)
        {
            if (scheme is null) { throw new ArgumentNullException(nameof(scheme)); }

            // Kiểm tra hết trước khi đổi gì, để scheme lỗi không làm mất màu đang dùng.
            var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in scheme.Colors)
            {
                colors[RequireKnownKey(pair.Key)] = ColorScheme.ParseColor(pair.Value);
            }

            RunOnUi(() =>
            {
                _customColors.Clear();
                foreach (KeyValuePair<string, Color> pair in colors) { _customColors[pair.Key] = pair.Value; }

                if (applyMode && scheme.Mode is ThemeMode mode)
                {
                    // Apply → ApplyCore đã dựng lại dictionary màu tuỳ biến; chỉ cần báo ColorsChanged.
                    Apply(_targetResources ?? Application.Current!.Resources, mode);
                    ColorsChanged?.Invoke(null, EventArgs.Empty);
                }
                else
                {
                    RefreshCustomColors();
                }
            });
        }

        // ----- nội bộ -----

        // Dictionary màu tuỳ biến có kiểu riêng để nhận ra (không có Source như dictionary chủ đề) mà không phải giữ tham chiếu.
        private sealed class CustomColorDictionary : ResourceDictionary { }

        // Quan hệ suy màu: khoá gốc → (khoá phụ thuộc, cách suy). Giá trị mặc định của các khoá phụ thuộc trong Theme.*.xaml được tính
        // bằng đúng công thức này, nên đặt lại đúng màu gốc mặc định cho ra đúng màu mặc định (không lệch giữa "mặc định" và "tuỳ biến").
        private static readonly (string Source, string Target, Func<Color, ApplicationTheme, Color> Derive)[] _derivations =
        {
            (ColorKeys.Accent, ColorKeys.AccentHover, (c, _) => Mix(c, Colors.White, 0.15)),
            (ColorKeys.Accent, ColorKeys.AccentPressed, (c, _) => Mix(c, Colors.Black, 0.15)),
            (ColorKeys.Accent, ColorKeys.AccentLight, (c, _) => Mix(c, Colors.White, 0.30)),
            (ColorKeys.Accent, ColorKeys.AccentDark, (c, _) => Mix(c, Colors.Black, 0.25)),
            (ColorKeys.Accent, ColorKeys.TextOnAccent, (c, _) => TextOn(c)),
            (ColorKeys.Accent, ColorKeys.AccentSubtle, (c, _) => WithAlpha(c, 0x26)),
            (ColorKeys.Accent, ColorKeys.AccentMedium, (c, _) => WithAlpha(c, 0x66)),
            (ColorKeys.Success, ColorKeys.SuccessSubtle, (c, t) => WithAlpha(c, SubtleAlpha(t))),
            (ColorKeys.Info, ColorKeys.InfoSubtle, (c, t) => WithAlpha(c, SubtleAlpha(t))),
            (ColorKeys.Warning, ColorKeys.WarningSubtle, (c, t) => WithAlpha(c, SubtleAlpha(t))),
            (ColorKeys.Error, ColorKeys.ErrorSubtle, (c, t) => WithAlpha(c, SubtleAlpha(t))),
            (ColorKeys.SelectionBackground, ColorKeys.SelectionHighlight, (c, _) => WithAlpha(c, 0x40)),
        };

        // Nền tối cần pha đậm hơn chút (0x33) để nền nhạt của trạng thái vẫn thấy được.
        private static byte SubtleAlpha(ApplicationTheme theme) => theme == ApplicationTheme.Dark ? (byte)0x33 : (byte)0x26;

        // Trộn màu với màu đích theo tỉ lệ (giữ alpha gốc); làm tròn AwayFromZero giống derive.py.
        private static Color Mix(Color color, Color target, double amount)
        {
            static byte Channel(byte from, byte to, double t) => (byte)Math.Round(from + (to - from) * t, MidpointRounding.AwayFromZero);
            return Color.FromArgb(color.A, Channel(color.R, target.R, amount), Channel(color.G, target.G, amount), Channel(color.B, target.B, amount));
        }

        private static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

        // Chữ trên nền màu: độ sáng YIQ ≥ 186 → chữ tối (#1B1B1B), ngược lại chữ trắng. Ngưỡng này giữ được chữ trắng trên màu nhấn mặc định #FF6B6B như trước.
        private static Color TextOn(Color background)
        {
            double yiq = (background.R * 299 + background.G * 587 + background.B * 114) / 1000.0;
            return yiq >= 186 ? Color.FromRgb(0x1B, 0x1B, 0x1B) : Colors.White;
        }

        private static string RequireKnownKey(string key)
        {
            if (key is null) { throw new ArgumentNullException(nameof(key)); }
            string baseKey = ColorKeys.Normalize(key);
            if (!ColorKeys.IsKnown(baseKey))
            {
                throw new ArgumentException($"Khoá màu '{key}' không thuộc bảng màu chuẩn. Xem ColorKeys hoặc Themes/ReadMe.md.", nameof(key));
            }
            return baseKey;
        }

        // Thao tác ResourceDictionary của Application phải chạy trên luồng UI.
        private static void RunOnUi(Action action)
        {
            Application? application = Application.Current;
            if (application is not null && !application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.Invoke(action);
                return;
            }
            action();
        }

        // Dựng lại dictionary màu tuỳ biến trên tài nguyên đang dùng rồi báo ColorsChanged.
        private static void RefreshCustomColors()
        {
            ResourceDictionary? resources = _targetResources ?? Application.Current?.Resources;
            if (resources is not null) { ApplyCustomColors(resources); }
            ColorsChanged?.Invoke(null, EventArgs.Empty);
        }

        // Gỡ dictionary màu tuỳ biến cũ rồi thêm bản mới vào CUỐI (thay cả dictionary thay vì sửa từng khoá: thêm/bớt MergedDictionaries
        // chắc chắn làm WPF cập nhật mọi DynamicResource, kể cả khi bỏ khoá).
        private static void ApplyCustomColors(ResourceDictionary resources)
        {
            for (int i = resources.MergedDictionaries.Count - 1; i >= 0; i--)
            {
                if (resources.MergedDictionaries[i] is CustomColorDictionary) { resources.MergedDictionaries.RemoveAt(i); }
            }

            if (_customColors.Count == 0) { return; }

            resources.MergedDictionaries.Add(BuildCustomDictionary(CurrentTheme));
        }

        private static CustomColorDictionary BuildCustomDictionary(ApplicationTheme theme)
        {
            // Màu suy ra trước, màu người dùng đặt trực tiếp sau → đặt trực tiếp luôn thắng màu suy ra.
            var values = new Dictionary<string, Color>(StringComparer.Ordinal);
            foreach ((string source, string target, Func<Color, ApplicationTheme, Color> derive) in _derivations)
            {
                if (_customColors.TryGetValue(source, out Color sourceColor)) { values[target] = derive(sourceColor, theme); }
            }
            foreach (KeyValuePair<string, Color> pair in _customColors) { values[pair.Key] = pair.Value; }

            var dictionary = new CustomColorDictionary();
            foreach (KeyValuePair<string, Color> pair in values)
            {
                var brush = new SolidColorBrush(pair.Value);
                brush.Freeze(); // brush dùng chung cho nhiều control, đóng băng để nhẹ và an toàn luồng.

                dictionary[ColorKeys.ColorKey(pair.Key)] = pair.Value;
                dictionary[ColorKeys.BrushKey(pair.Key)] = brush;

                // Khoá cũ (obsolete) trỏ tới khoá này cũng phải đổi theo, nếu không control/ứng dụng còn dùng khoá cũ sẽ lệch màu.
                if (ColorKeys.LegacyColorAliases.TryGetValue(pair.Key, out string[]? colorAliases))
                {
                    foreach (string alias in colorAliases) { dictionary[alias] = pair.Value; }
                }
                if (ColorKeys.LegacyBrushAliases.TryGetValue(pair.Key, out string[]? brushAliases))
                {
                    foreach (string alias in brushAliases) { dictionary[alias] = brush; }
                }
            }
            return dictionary;
        }
    }
}
