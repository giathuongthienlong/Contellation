using Contellation.Custom.Core.Themes;
using Contellation.Custom.Enums.Control;

namespace Contellation.Custom.Maui.Themes
{
    /// <summary>
    /// ResourceDictionary chứa bộ màu và kích thước chuẩn của Contellation cho MAUI,
    /// dựng từ <see cref="ThemePalette"/> và <see cref="ThemeKeys"/> (cùng tên khoá với WPF).
    /// </summary>
    /// <remarks>
    /// Mọi khoá màu là <see cref="Color"/> (cả khoá chính lẫn khoá trong <see cref="ThemeKeys.Colors"/>).
    /// Kích thước: <see cref="ThemeKeys.ControlCornerRadius"/> và <see cref="ThemeKeys.ControlBorderThickness"/>
    /// là <see cref="double"/>, <see cref="ThemeKeys.ControlPadding"/> là <see cref="Thickness"/>,
    /// <see cref="ThemeKeys.ControlFontSize"/> là <see cref="double"/>.
    /// </remarks>
    public class ContellationTheme : ResourceDictionary
    {
        /// <summary>
        /// Tạo bộ tài nguyên cho chủ đề <paramref name="_theme"/> (Unknown → Light; Dark; HighContrast có bộ màu riêng).
        /// </summary>
        public ContellationTheme(ApplicationTheme _theme)
        {
            Theme = _theme == ApplicationTheme.Dark || _theme == ApplicationTheme.HighContrast
                ? _theme
                : ApplicationTheme.Light;

            foreach (KeyValuePair<string, string> item in ThemePalette.Get(Theme))
            {
                Color color = Color.FromArgb(item.Value);
                this[item.Key] = color;
                this[ToColorKey(item.Key)] = color;
            }

            this[ThemeKeys.ControlCornerRadius] = 4d;
            this[ThemeKeys.ControlBorderThickness] = 1d;
            this[ThemeKeys.ControlPadding] = new Thickness(11, 5, 11, 6);
            this[ThemeKeys.ControlFontSize] = 14d;
        }

        /// <summary>
        /// Chủ đề thực tế của bộ tài nguyên (<see cref="ApplicationTheme.Light"/>, <see cref="ApplicationTheme.Dark"/> hoặc <see cref="ApplicationTheme.HighContrast"/>).
        /// </summary>
        public ApplicationTheme Theme { get; }

        private static string ToColorKey(string _key)
        {
            return _key.Contains("Brush") ? _key.Replace("Brush", "Color") : _key + "Color";
        }
    }

    /// <summary>
    /// Bộ tài nguyên sáng - dùng được trong XAML: <c>&lt;themes:LightTheme /&gt;</c>.
    /// </summary>
    public class LightTheme : ContellationTheme
    {
        /// <summary>Tạo bộ tài nguyên sáng.</summary>
        public LightTheme() : base(ApplicationTheme.Light) { }
    }

    /// <summary>
    /// Bộ tài nguyên tối - dùng được trong XAML: <c>&lt;themes:DarkTheme /&gt;</c>.
    /// </summary>
    public class DarkTheme : ContellationTheme
    {
        /// <summary>Tạo bộ tài nguyên tối.</summary>
        public DarkTheme() : base(ApplicationTheme.Dark) { }
    }
}
