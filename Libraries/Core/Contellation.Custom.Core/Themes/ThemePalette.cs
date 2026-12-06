using Contellation.Custom.Enums.Control;
using System.Collections.Generic;

namespace Contellation.Custom.Core.Themes
{
    /// <summary>
    /// Giá trị màu (dạng chuỗi <c>#AARRGGBB</c>) của bộ màu Light/Dark/HighContrast theo <see cref="ThemeKeys"/>.
    /// </summary>
    /// <remarks>
    /// MAUI dựng ResourceDictionary trực tiếp từ đây. WPF dùng file XAML tĩnh (Themes/Theme.Light.xaml, Theme.Dark.xaml, Theme.HighContrast.xaml)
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
            [ThemeKeys.ControlHighlightBackground] = "#14000000",
            [ThemeKeys.ControlSelectionBrush] = "#FF559CE4",
            [ThemeKeys.ControlSelectionForeground] = "#FFFFFFFF",
            [ThemeKeys.ControlBorderBrushStrong] = "#FF2D3236",
            [ThemeKeys.ControlFocusIndicatorBrush] = "#FFABCFF2",
            [ThemeKeys.ControlSubtleBackground] = "#0A000000",
            [ThemeKeys.DataGridBorderBrush] = "#FF444444",
            [ThemeKeys.DataGridRowAccent] = "#FF7381F9",
            [ThemeKeys.DataGridRowAccentDark] = "#FF211AA9",
            [ThemeKeys.DataGridRowAccentHover] = "#FF3843C4",
            [ThemeKeys.DataGridRowSelectedStart] = "#77000000",
            [ThemeKeys.DataGridRowSelectedEnd] = "#FF808080",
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
            [ThemeKeys.ControlHighlightBackground] = "#15FFFFFF",
            [ThemeKeys.ControlSelectionBrush] = "#FF559CE4",
            [ThemeKeys.ControlSelectionForeground] = "#FFFFFFFF",
            [ThemeKeys.ControlBorderBrushStrong] = "#FFB0B0B0",
            [ThemeKeys.ControlFocusIndicatorBrush] = "#FF6CB4F5",
            [ThemeKeys.ControlSubtleBackground] = "#0DFFFFFF",
            [ThemeKeys.DataGridBorderBrush] = "#FF6E6E6E",
            [ThemeKeys.DataGridRowAccent] = "#FF4A56C7",
            [ThemeKeys.DataGridRowAccentDark] = "#FF1B1680",
            [ThemeKeys.DataGridRowAccentHover] = "#FF2E37A0",
            [ThemeKeys.DataGridRowSelectedStart] = "#77FFFFFF",
            [ThemeKeys.DataGridRowSelectedEnd] = "#FF5A5A5A",
        };

        /// <summary>Bộ màu tương phản cao (nền đen, chữ trắng, nhấn vàng).</summary>
        public static IReadOnlyDictionary<string, string> HighContrast { get; } = new Dictionary<string, string>
        {
            [ThemeKeys.AccentBrush] = "#FFFFFF00",
            [ThemeKeys.AccentBrushLight] = "#FFFFFF66",
            [ThemeKeys.AccentBrushDark] = "#FFCCCC00",
            [ThemeKeys.AccentForeground] = "#FF000000",
            [ThemeKeys.ControlForeground] = "#FFFFFFFF",
            [ThemeKeys.ControlForegroundSecondary] = "#FFE0E0E0",
            [ThemeKeys.ControlPlaceholderForeground] = "#FFBFBFBF",
            [ThemeKeys.ControlBackground] = "#FF000000",
            [ThemeKeys.ControlBackgroundPointerOver] = "#FF1A1A1A",
            [ThemeKeys.ControlBackgroundPressed] = "#FF333333",
            [ThemeKeys.ControlBorderBrush] = "#FFFFFFFF",
            [ThemeKeys.ControlBorderBrushPointerOver] = "#FFFFFF00",
            [ThemeKeys.ControlBorderBrushFocused] = "#FF00FFFF",
            [ThemeKeys.ControlDisabledBackground] = "#FF000000",
            [ThemeKeys.ControlDisabledForeground] = "#FF3FF23F",
            [ThemeKeys.ControlDisabledBorderBrush] = "#FF3FF23F",
            [ThemeKeys.WindowBackground] = "#FF000000",
            [ThemeKeys.WindowForeground] = "#FFFFFFFF",
            [ThemeKeys.WindowBorderBrush] = "#FFFFFFFF",
            [ThemeKeys.TitleBarBackground] = "#FF000000",
            [ThemeKeys.TitleBarAreaBackground] = "#FF000000",
            [ThemeKeys.OverlayBrush] = "#CC000000",
            [ThemeKeys.PopupBackground] = "#FF000000",
            [ThemeKeys.PopupBorderBrush] = "#FFFFFFFF",
            [ThemeKeys.SeparatorBrush] = "#FFFFFFFF",
            [ThemeKeys.InfoBrush] = "#FF1AEBFF",
            [ThemeKeys.SuccessBrush] = "#FF3FF23F",
            [ThemeKeys.CautionBrush] = "#FFFFFF00",
            [ThemeKeys.DangerBrush] = "#FFFF4D4D",
            [ThemeKeys.ControlHighlightBackground] = "#33FFFFFF",
            [ThemeKeys.ControlSelectionBrush] = "#FF1AEBFF",
            [ThemeKeys.ControlSelectionForeground] = "#FF000000",
            [ThemeKeys.ControlBorderBrushStrong] = "#FFFFFFFF",
            [ThemeKeys.ControlFocusIndicatorBrush] = "#FFFFFF00",
            [ThemeKeys.ControlSubtleBackground] = "#1AFFFFFF",
            [ThemeKeys.DataGridBorderBrush] = "#FFFFFFFF",
            [ThemeKeys.DataGridRowAccent] = "#FF004C99",
            [ThemeKeys.DataGridRowAccentDark] = "#FF003366",
            [ThemeKeys.DataGridRowAccentHover] = "#FF0066CC",
            [ThemeKeys.DataGridRowSelectedStart] = "#66FFFFFF",
            [ThemeKeys.DataGridRowSelectedEnd] = "#FF404040",
        };

        /// <summary>
        /// Bộ màu theo <paramref name="_theme"/>: <see cref="ApplicationTheme.Dark"/> → <see cref="Dark"/>,
        /// <see cref="ApplicationTheme.HighContrast"/> → <see cref="HighContrast"/>, còn lại → <see cref="Light"/>.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Get(ApplicationTheme _theme)
        {
            return _theme == ApplicationTheme.HighContrast ? HighContrast : _theme == ApplicationTheme.Dark ? Dark : Light;
        }
    }
}
