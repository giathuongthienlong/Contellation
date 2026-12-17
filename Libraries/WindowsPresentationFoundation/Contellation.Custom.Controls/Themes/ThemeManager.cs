using Contellation.Custom.Enums.Control;
using System.Windows;

namespace Contellation.Custom.Themes
{
    /// <summary>
    /// Đổi chủ đề Light/Dark/HighContrast lúc chạy cho ứng dụng WPF dùng Contellation.Custom.
    /// </summary>
    /// <remarks>
    /// Cách hoạt động: thay (hoặc thêm) dictionary <c>Themes/Theme.Light.xaml</c> / <c>Themes/Theme.Dark.xaml</c>
    /// vào cuối <see cref="ResourceDictionary.MergedDictionaries"/> của tài nguyên được chọn (mặc định
    /// <see cref="Application.Resources"/>). Dictionary merge sau cùng được ưu tiên nên ghi đè bộ Light mặc định
    /// nằm trong Generic/Style.xaml. Chỉ những chỗ dùng <c>DynamicResource</c> với khoá chủ đề
    /// (xem <c>Contellation.Custom.Core.Themes.ThemeKeys</c>) mới đổi màu; <c>StaticResource</c> và khoá palette
    /// cố định (Col_xxxxxx) không đổi.
    /// </remarks>
    public static class ThemeManager
    {
        private const string ThemeFolder = "/Themes/";
        private const string LightFileName = "Theme.Light.xaml";
        private const string DarkFileName = "Theme.Dark.xaml";
        private const string HighContrastFileName = "Theme.HighContrast.xaml";

        /// <summary>
        /// Chủ đề đang áp dụng (mặc định <see cref="ApplicationTheme.Light"/> - bộ màu có sẵn trong Generic/Style.xaml).
        /// </summary>
        public static ApplicationTheme CurrentTheme { get; private set; } = ApplicationTheme.Light;

        /// <summary>
        /// Xảy ra sau khi <see cref="Apply(ApplicationTheme)"/> đổi chủ đề.
        /// </summary>
        public static event EventHandler<ApplicationTheme>? ThemeChanged;

        /// <summary>
        /// Đường dẫn pack của dictionary màu ứng với <paramref name="theme"/>.
        /// <see cref="ApplicationTheme.Unknown"/> → Light; <see cref="ApplicationTheme.HighContrast"/> → Theme.HighContrast.xaml.
        /// </summary>
        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        public static Uri GetThemeUri(ApplicationTheme theme)
        {
            // Đổi tên: tham số _theme → theme (CODING_CONVENTIONS: tham số camelCase); biến cục bộ theme → normalized để không trùng tên tham số.
            ApplicationTheme normalized = Normalize(theme);
            string file = normalized == ApplicationTheme.Dark ? DarkFileName
                        : normalized == ApplicationTheme.HighContrast ? HighContrastFileName
                        : LightFileName;
            return new Uri($"pack://application:,,,/Contellation.Custom;component/Themes/{file}", UriKind.Absolute);
        }

        /// <summary>
        /// Áp dụng chủ đề cho toàn ứng dụng (<see cref="Application.Current"/>).
        /// </summary>
        /// <exception cref="InvalidOperationException">Chưa có <see cref="Application.Current"/>.</exception>
        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        public static void Apply(ApplicationTheme theme)
        {
            Application application = Application.Current
                ?? throw new InvalidOperationException("ThemeManager.Apply cần Application.Current (gọi sau khi App khởi tạo).");

            if (!application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.Invoke(() => Apply(theme));
                return;
            }

            Apply(application.Resources, theme);
        }

        /// <summary>
        /// Áp dụng chủ đề cho một <see cref="ResourceDictionary"/> cụ thể (ví dụ Resources của một cửa sổ).
        /// </summary>
        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        public static void Apply(ResourceDictionary resources, ApplicationTheme theme)
        {
            if (resources is null) { throw new ArgumentNullException(nameof(resources)); }

            // Đổi tên: tham số _resources/_theme → resources/theme (CODING_CONVENTIONS: tham số camelCase); biến cục bộ theme → normalized để không trùng tên tham số.
            ApplicationTheme normalized = Normalize(theme);

            for (int i = resources.MergedDictionaries.Count - 1; i >= 0; i--)
            {
                if (IsThemeDictionary(resources.MergedDictionaries[i]))
                {
                    resources.MergedDictionaries.RemoveAt(i);
                }
            }

            resources.MergedDictionaries.Add(new ResourceDictionary { Source = GetThemeUri(normalized) });

            CurrentTheme = normalized;
            ThemeChanged?.Invoke(null, normalized);
        }

        /// <summary>
        /// Đổi qua lại giữa Light và Dark (đang ở HighContrast thì chuyển về Light).
        /// </summary>
        public static void Toggle()
        {
            Apply(CurrentTheme == ApplicationTheme.Light ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private static ApplicationTheme Normalize(ApplicationTheme theme)
        {
            return theme is ApplicationTheme.Dark or ApplicationTheme.HighContrast
                ? theme
                : ApplicationTheme.Light;
        }

        // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): bỏ tiền tố _ ở tham số; chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng.
        private static bool IsThemeDictionary(ResourceDictionary dictionary)
        {
            string? source = dictionary.Source?.OriginalString;
            if (string.IsNullOrEmpty(source)) { return false; }

            return source.EndsWith(ThemeFolder + LightFileName, StringComparison.OrdinalIgnoreCase)
                || source.EndsWith(ThemeFolder + DarkFileName, StringComparison.OrdinalIgnoreCase)
                || source.EndsWith(ThemeFolder + HighContrastFileName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
