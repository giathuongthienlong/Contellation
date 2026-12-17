using Contellation.Custom.Enums.Control;
using System.Windows;

namespace Contellation.Custom.Themes
{
    /// <summary>
    /// Đổi chủ đề Light/Dark/HighContrast/Theo Windows và màu tuỳ biến lúc chạy cho ứng dụng WPF dùng Contellation.Custom.
    /// </summary>
    /// <remarks>
    /// Cách hoạt động: thay (hoặc thêm) dictionary <c>Themes/Theme.Light.xaml</c> / <c>Theme.Dark.xaml</c> / <c>Theme.HighContrast.xaml</c>
    /// vào cuối <see cref="ResourceDictionary.MergedDictionaries"/> của tài nguyên được chọn (mặc định
    /// <see cref="Application.Resources"/>). Dictionary merge sau cùng được ưu tiên nên ghi đè bộ Light mặc định
    /// nằm trong Generic/Style.xaml. Sau đó dictionary màu tuỳ biến (nếu có, xem <see cref="SetColor"/>) được thêm lại vào cuối
    /// để màu người dùng chọn luôn thắng và giữ nguyên khi đổi chủ đề.
    /// Chỉ những chỗ dùng <c>DynamicResource</c> mới đổi màu; tên khoá xem <see cref="ColorKeys"/> và <c>Themes/ReadMe.md</c>.
    /// Đổi (pt56u): thêm <see cref="ThemeMode.FollowWindows"/> (ThemeManager.SystemTheme.cs) và màu tuỳ biến
    /// (ThemeManager.CustomColors.cs); lớp chuyển sang <c>partial</c> để tách phần việc theo quy ước "Lớp.PhầnViệc.cs".
    /// </remarks>
    public static partial class ThemeManager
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
        /// Chế độ chủ đề hiện tại (mặc định <see cref="ThemeMode.Light"/>). Khi là <see cref="ThemeMode.FollowWindows"/>,
        /// <see cref="CurrentTheme"/> cho biết chủ đề đang hiển thị thực tế (Light/Dark/HighContrast).
        /// </summary>
        // Thêm (pt56u): cần phân biệt "đang Dark vì người dùng chọn Dark" với "đang Dark vì Windows đang Dark" để biết có theo dõi hệ thống hay không.
        public static ThemeMode CurrentMode { get; private set; } = ThemeMode.Light;

        /// <summary>
        /// Xảy ra sau khi đổi chủ đề hiển thị (gọi <see cref="Apply(ApplicationTheme)"/>/<see cref="Apply(ThemeMode)"/>,
        /// hoặc Windows đổi Light/Dark/tương phản cao khi đang ở <see cref="ThemeMode.FollowWindows"/>).
        /// </summary>
        public static event EventHandler<ApplicationTheme>? ThemeChanged;

        // Thêm (pt56u): tài nguyên đã nhận chủ đề gần nhất; FollowWindows và SetColor cần biết áp lại vào đâu khi không có tham số resources.
        private static ResourceDictionary? _targetResources;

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
        /// Áp dụng chế độ chủ đề cho toàn ứng dụng: Light, Dark, HighContrast hoặc <see cref="ThemeMode.FollowWindows"/> (theo Windows, tự cập nhật).
        /// </summary>
        /// <exception cref="InvalidOperationException">Chưa có <see cref="Application.Current"/>.</exception>
        // Thêm (pt56u): yêu cầu "Theo Windows"; dùng enum WPF riêng ThemeMode để không đổi enum ApplicationTheme dùng chung với MAUI.
        public static void Apply(ThemeMode mode)
        {
            Application application = Application.Current
                ?? throw new InvalidOperationException("ThemeManager.Apply cần Application.Current (gọi sau khi App khởi tạo).");

            if (!application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.Invoke(() => Apply(mode));
                return;
            }

            Apply(application.Resources, mode);
        }

        /// <summary>
        /// Áp dụng chế độ chủ đề cho một <see cref="ResourceDictionary"/> cụ thể.
        /// </summary>
        // Thêm (pt56u): bản có tham số resources, cùng mẫu với Apply(ResourceDictionary, ApplicationTheme).
        public static void Apply(ResourceDictionary resources, ThemeMode mode)
        {
            if (resources is null) { throw new ArgumentNullException(nameof(resources)); }

            ApplicationTheme theme = mode switch
            {
                ThemeMode.Dark => ApplicationTheme.Dark,
                ThemeMode.HighContrast => ApplicationTheme.HighContrast,
                ThemeMode.FollowWindows => GetSystemTheme(),
                _ => ApplicationTheme.Light,
            };

            CurrentMode = mode;
            ApplyCore(resources, theme);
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

            // Đổi (pt56u): chọn chủ đề cụ thể nghĩa là thoát chế độ FollowWindows (ngừng theo dõi Windows trong ApplyCore).
            CurrentMode = normalized == ApplicationTheme.Dark ? ThemeMode.Dark
                        : normalized == ApplicationTheme.HighContrast ? ThemeMode.HighContrast
                        : ThemeMode.Light;
            ApplyCore(resources, normalized);
        }

        // Thêm (pt56u): phần chung của mọi Apply - thay dictionary chủ đề, đặt lại màu tuỳ biến ở cuối, bật/tắt theo dõi Windows rồi báo sự kiện.
        // CurrentMode phải được đặt TRƯỚC khi gọi để UpdateSystemWatching và handler ThemeChanged thấy đúng chế độ.
        private static void ApplyCore(ResourceDictionary resources, ApplicationTheme theme)
        {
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
            _targetResources = resources;

            // Thêm (pt56u): màu tuỳ biến phải nằm SAU dictionary chủ đề vừa thêm thì mới thắng; tính lại vì màu suy ra (ví dụ nền nhạt của trạng thái) phụ thuộc chủ đề.
            ApplyCustomColors(resources);

            // Thêm (pt56u): chỉ theo dõi Windows khi cần (FollowWindows, hoặc đang HighContrast để cập nhật SystemColors); rời chế độ thì huỷ đăng ký.
            UpdateSystemWatching();

            ThemeChanged?.Invoke(null, normalized);
        }

        /// <summary>
        /// Đổi qua lại giữa Light và Dark (đang ở HighContrast thì chuyển về Light). Nếu đang <see cref="ThemeMode.FollowWindows"/>
        /// thì thoát chế độ đó và dùng chủ đề ngược với chủ đề đang hiển thị.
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
