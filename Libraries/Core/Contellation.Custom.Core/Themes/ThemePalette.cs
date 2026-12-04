using Contellation.Custom.Enums.Control;
using System.Collections.Generic;

namespace Contellation.Custom.Core.Themes
{
    /// <summary>
    /// Giá trị màu (dạng chuỗi <c>#AARRGGBB</c>) của bộ màu Light/Dark theo <see cref="ThemeKeys"/>.
    /// </summary>
    /// <remarks>
    /// MAUI dựng ResourceDictionary trực tiếp từ đây. WPF dùng file XAML tĩnh (Themes/Theme.Light.xaml, Theme.Dark.xaml)
    /// có cùng giá trị - khi đổi màu phải sửa cả hai nơi (ReadMe có bảng đối chiếu).
    /// </remarks>
    public static class ThemePalette
    {
        /// <summary>Bộ màu sáng (mặc định).</summary>
        public static IReadOnlyDictionary<string, string> Light { get; } = new Dictionary<string, string>
        {
            [ThemeKeys.AccentBrush] = "#FFFF6B6B",
            [ThemeKeys.AccentBrushLight] = "#FFFF8E8E",
            [ThemeKeys.AccentBrushDark] = "#FFE04A4A",
            [ThemeKeys.AccentForeground] = "#FFFFFFFF",
            [ThemeKeys.ControlForeground] = "#FF2B2B2B",
            [ThemeKeys.ControlForegroundSecondary] = "#FFA6A6A6",
            [ThemeKeys.ControlPlaceholderForeground] = "#FFAAAAAA",
            [ThemeKeys.ControlBackground] = "#FFFFFFFF",
            [ThemeKeys.ControlBackgroundPointerOver] = "#FFF0F0F0",
            [ThemeKeys.ControlBackgroundPressed] = "#FFE0E0E0",
            [ThemeKeys.ControlBorderBrush] = "#FFCCCCCC",
            [ThemeKeys.ControlBorderBrushPointerOver] = "#FFFF6B6B",
            [ThemeKeys.ControlBorderBrushFocused] = "#FFFF6B6B",
            [ThemeKeys.ControlDisabledBackground] = "#FFF5F5F5",
            [ThemeKeys.ControlDisabledForeground] = "#FFAAAAAA",
            [ThemeKeys.ControlDisabledBorderBrush] = "#FFD0D0D0",
            [ThemeKeys.WindowBackground] = "#FFFFFFFF",
            [ThemeKeys.WindowForeground] = "#FF2B2B2B",
            [ThemeKeys.WindowBorderBrush] = "#FF262E2F",
            [ThemeKeys.TitleBarBackground] = "#FFA4DFE9",
            [ThemeKeys.TitleBarAreaBackground] = "#FFD3E3FD",
            [ThemeKeys.OverlayBrush] = "#80000000",
            [ThemeKeys.PopupBackground] = "#FFFFFFFF",
            [ThemeKeys.PopupBorderBrush] = "#33000000",
            [ThemeKeys.SeparatorBrush] = "#FFE0E0E0",
            [ThemeKeys.InfoBrush] = "#FF03A9F4",
            [ThemeKeys.SuccessBrush] = "#FF4CAF50",
            [ThemeKeys.CautionBrush] = "#FFFF9800",
            [ThemeKeys.DangerBrush] = "#FFF44336",
        };

        /// <summary>Bộ màu tối.</summary>
        public static IReadOnlyDictionary<string, string> Dark { get; } = new Dictionary<string, string>
        {
            [ThemeKeys.AccentBrush] = "#FFFF6B6B",
            [ThemeKeys.AccentBrushLight] = "#FFFF8E8E",
            [ThemeKeys.AccentBrushDark] = "#FFE04A4A",
            [ThemeKeys.AccentForeground] = "#FFFFFFFF",
            [ThemeKeys.ControlForeground] = "#FFF3F3F3",
            [ThemeKeys.ControlForegroundSecondary] = "#FFB3B3B3",
            [ThemeKeys.ControlPlaceholderForeground] = "#FF8A8A8A",
            [ThemeKeys.ControlBackground] = "#FF2B2B2B",
            [ThemeKeys.ControlBackgroundPointerOver] = "#FF3A3A3A",
            [ThemeKeys.ControlBackgroundPressed] = "#FF454545",
            [ThemeKeys.ControlBorderBrush] = "#FF4A4A4A",
            [ThemeKeys.ControlBorderBrushPointerOver] = "#FFFF6B6B",
            [ThemeKeys.ControlBorderBrushFocused] = "#FFFF6B6B",
            [ThemeKeys.ControlDisabledBackground] = "#FF262626",
            [ThemeKeys.ControlDisabledForeground] = "#FF6E6E6E",
            [ThemeKeys.ControlDisabledBorderBrush] = "#FF3A3A3A",
            [ThemeKeys.WindowBackground] = "#FF202020",
            [ThemeKeys.WindowForeground] = "#FFF3F3F3",
            [ThemeKeys.WindowBorderBrush] = "#FF3A3A3A",
            [ThemeKeys.TitleBarBackground] = "#FF2D3236",
            [ThemeKeys.TitleBarAreaBackground] = "#FF212D3B",
            [ThemeKeys.OverlayBrush] = "#99000000",
            [ThemeKeys.PopupBackground] = "#FF2B2B2B",
            [ThemeKeys.PopupBorderBrush] = "#FF4A4A4A",
            [ThemeKeys.SeparatorBrush] = "#FF3A3A3A",
            [ThemeKeys.InfoBrush] = "#FF03A9F4",
            [ThemeKeys.SuccessBrush] = "#FF4CAF50",
            [ThemeKeys.CautionBrush] = "#FFFF9800",
            [ThemeKeys.DangerBrush] = "#FFF44336",
        };

        /// <summary>
        /// Bộ màu theo <paramref name="_theme"/>: <see cref="ApplicationTheme.Dark"/> và <see cref="ApplicationTheme.HighContrast"/> → <see cref="Dark"/>,
        /// còn lại → <see cref="Light"/>.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Get(ApplicationTheme _theme)
        {
            return _theme == ApplicationTheme.Dark || _theme == ApplicationTheme.HighContrast ? Dark : Light;
        }
    }
}
