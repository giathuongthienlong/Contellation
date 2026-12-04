using Contellation.Custom.Enums.Control;
using System.Windows;

namespace Contellation.Custom.Themes
{
    /// <summary>
    /// Đổi chủ đề Light/Dark lúc chạy cho ứng dụng WPF dùng Contellation.Custom.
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

        /// <summary>
        /// Chủ đề đang áp dụng (mặc định <see cref="ApplicationTheme.Light"/> - bộ màu có sẵn trong Generic/Style.xaml).
        /// </summary>
        public static ApplicationTheme CurrentTheme { get; private set; } = ApplicationTheme.Light;

        /// <summary>
        /// Xảy ra sau khi <see cref="Apply(ApplicationTheme)"/> đổi chủ đề.
        /// </summary>
        public static event EventHandler<ApplicationTheme>? ThemeChanged;

        /// <summary>
        /// Đường dẫn pack của dictionary màu ứng với <paramref name="_theme"/>.
        /// <see cref="ApplicationTheme.Unknown"/> → Light; <see cref="ApplicationTheme.HighContrast"/> → Dark (chưa có bộ riêng).
        /// </summary>
        public static Uri GetThemeUri(ApplicationTheme _theme)
        {
            string file = Normalize(_theme) == ApplicationTheme.Dark ? DarkFileName : LightFileName;
            return new Uri($"pack://application:,,,/Contellation.Custom;component/Themes/{file}", UriKind.Absolute);
        }

        /// <summary>
        /// Áp dụng chủ đề cho toàn ứng dụng (<see cref="Application.Current"/>).
        /// </summary>
        /// <exception cref="InvalidOperationException">Chưa có <see cref="Application.Current"/>.</exception>
        public static void Apply(ApplicationTheme _theme)
        {
            Application application = Application.Current
                ?? throw new InvalidOperationException("ThemeManager.Apply cần Application.Current (gọi sau khi App khởi tạo).");

            if (!application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.Invoke(() => Apply(_theme));
                return;
            }

            Apply(application.Resources, _theme);
        }

        /// <summary>
        /// Áp dụng chủ đề cho một <see cref="ResourceDictionary"/> cụ thể (ví dụ Resources của một cửa sổ).
        /// </summary>
        public static void Apply(ResourceDictionary _resources, ApplicationTheme _theme)
        {
            if (_resources is null) { throw new ArgumentNullException(nameof(_resources)); }

            ApplicationTheme theme = Normalize(_theme);

            for (int i = _resources.MergedDictionaries.Count - 1; i >= 0; i--)
            {
                if (IsThemeDictionary(_resources.MergedDictionaries[i]))
                {
                    _resources.MergedDictionaries.RemoveAt(i);
                }
            }

            _resources.MergedDictionaries.Add(new ResourceDictionary { Source = GetThemeUri(theme) });

            CurrentTheme = theme;
            ThemeChanged?.Invoke(null, theme);
        }

        /// <summary>
        /// Đổi qua lại giữa Light và Dark.
        /// </summary>
        public static void Toggle()
        {
            Apply(CurrentTheme == ApplicationTheme.Dark ? ApplicationTheme.Light : ApplicationTheme.Dark);
        }

        private static ApplicationTheme Normalize(ApplicationTheme _theme)
        {
            return _theme is ApplicationTheme.Dark or ApplicationTheme.HighContrast
                ? ApplicationTheme.Dark
                : ApplicationTheme.Light;
        }

        private static bool IsThemeDictionary(ResourceDictionary _dictionary)
        {
            string? source = _dictionary.Source?.OriginalString;
            if (string.IsNullOrEmpty(source)) { return false; }

            return source.EndsWith(ThemeFolder + LightFileName, StringComparison.OrdinalIgnoreCase)
                || source.EndsWith(ThemeFolder + DarkFileName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
