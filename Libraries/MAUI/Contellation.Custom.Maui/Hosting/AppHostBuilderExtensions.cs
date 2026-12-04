using Contellation.Custom.Enums.Control;
using Contellation.Custom.Maui.Themes;
using Microsoft.Maui.Handlers;

namespace Contellation.Custom.Maui.Hosting
{
    /// <summary>
    /// Đăng ký thư viện Contellation.Custom.Maui trong <c>MauiProgram</c>.
    /// </summary>
    public static class AppHostBuilderExtensions
    {
        private const string MapperKey = "Contellation.Custom.Maui.Theme";
        private static bool _mapped;

        /// <summary>
        /// Bật Contellation controls: khi Application khởi tạo, nếu App chưa tự merge
        /// <see cref="ContellationTheme"/> (LightTheme/DarkTheme) thì tự thêm bộ <paramref name="_defaultTheme"/>.
        /// </summary>
        /// <example>
        /// <code>
        /// builder.UseMauiApp&lt;App&gt;().UseContellationControls(ApplicationTheme.Light);
        /// </code>
        /// </example>
        public static MauiAppBuilder UseContellationControls(this MauiAppBuilder _builder, ApplicationTheme _defaultTheme = ApplicationTheme.Light)
        {
            ArgumentNullException.ThrowIfNull(_builder);

            ThemeManager.DefaultTheme = _defaultTheme;

            if (!_mapped)
            {
                _mapped = true;
                // Chạy khi handler của Application được gắn (sau khi App và App.xaml đã khởi tạo).
                ApplicationHandler.Mapper.AppendToMapping(MapperKey, (_handler, _application) =>
                    ThemeManager.EnsureApplied(_application as Application));
            }

            return _builder;
        }
    }
}
