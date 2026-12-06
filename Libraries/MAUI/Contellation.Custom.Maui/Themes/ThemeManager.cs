using Contellation.Custom.Enums.Control;

namespace Contellation.Custom.Maui.Themes
{
    /// <summary>
    /// Đổi chủ đề Light/Dark/HighContrast lúc chạy cho ứng dụng MAUI dùng Contellation.Custom.Maui.
    /// </summary>
    /// <remarks>
    /// Thay <see cref="ContellationTheme"/> trong <see cref="ResourceDictionary.MergedDictionaries"/> của
    /// <see cref="Application.Resources"/> và đặt <see cref="Application.UserAppTheme"/> tương ứng để control gốc của
    /// nền tảng cũng đổi theo. Chỉ những chỗ dùng <c>DynamicResource</c> / <c>SetDynamicResource</c> mới cập nhật.
    /// </remarks>
    public static class ThemeManager
    {
        /// <summary>
        /// Chủ đề đang áp dụng.
        /// </summary>
        public static ApplicationTheme CurrentTheme { get; private set; } = ApplicationTheme.Light;

        /// <summary>
        /// Chủ đề sẽ áp dụng khi ứng dụng khởi động nếu App chưa tự merge bộ tài nguyên nào
        /// (đặt bởi <see cref="Hosting.AppHostBuilderExtensions.UseContellationControls"/>).
        /// </summary>
        public static ApplicationTheme DefaultTheme { get; set; } = ApplicationTheme.Light;

        /// <summary>
        /// Xảy ra sau khi chủ đề được áp dụng.
        /// </summary>
        public static event EventHandler<ApplicationTheme>? ThemeChanged;

        /// <summary>
        /// Áp dụng chủ đề cho <see cref="Application.Current"/>; không làm gì nếu chưa có Application.
        /// </summary>
        /// <returns><c>true</c> nếu đã áp dụng.</returns>
        public static bool Apply(ApplicationTheme _theme)
        {
            Application? application = Application.Current;
            if (application is null) { return false; }

            if (application.Dispatcher.IsDispatchRequired)
            {
                application.Dispatcher.Dispatch(() => Apply(_theme));
                return true;
            }

            Apply(application.Resources, _theme);
            application.UserAppTheme = CurrentTheme == ApplicationTheme.Light ? AppTheme.Light : AppTheme.Dark;
            return true;
        }

        /// <summary>
        /// Áp dụng chủ đề cho một <see cref="ResourceDictionary"/> cụ thể (ví dụ Resources của một trang).
        /// </summary>
        public static void Apply(ResourceDictionary _resources, ApplicationTheme _theme)
        {
            ArgumentNullException.ThrowIfNull(_resources);

            foreach (ResourceDictionary old in _resources.MergedDictionaries.OfType<ContellationTheme>().ToList())
            {
                _resources.MergedDictionaries.Remove(old);
            }

            var theme = new ContellationTheme(_theme);
            _resources.MergedDictionaries.Add(theme);

            CurrentTheme = theme.Theme;
            ThemeChanged?.Invoke(null, CurrentTheme);
        }

        /// <summary>
        /// Đổi qua lại giữa Light và Dark (đang ở HighContrast thì chuyển về Light).
        /// </summary>
        public static bool Toggle()
        {
            return Apply(CurrentTheme == ApplicationTheme.Light ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }

        /// <summary>
        /// Áp dụng <see cref="DefaultTheme"/> nếu <see cref="Application.Resources"/> chưa có <see cref="ContellationTheme"/>.
        /// </summary>
        internal static void EnsureApplied(Application? _application)
        {
            if (_application is null) { return; }

            if (_application.Resources.MergedDictionaries.OfType<ContellationTheme>().FirstOrDefault() is ContellationTheme existing)
            {
                CurrentTheme = existing.Theme;
                return;
            }

            Apply(_application.Resources, DefaultTheme);
        }
    }
}
