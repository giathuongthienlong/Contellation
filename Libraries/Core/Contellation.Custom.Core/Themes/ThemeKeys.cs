using System.Collections.Generic;

namespace Contellation.Custom.Core.Themes
{
    /// <summary>
    /// Tên khoá tài nguyên chủ đề chuẩn hoá, dùng chung cho WPF (Themes/Theme.Light.xaml, Theme.Dark.xaml)
    /// và MAUI (Contellation.Custom.Maui: LightTheme / DarkTheme, dựng từ <see cref="ThemePalette"/>).
    /// </summary>
    /// <remarks>
    /// WPF: khoá chính là <c>SolidColorBrush</c>, khoá trong <see cref="Colors"/> là <c>Color</c> cùng giá trị.<br/>
    /// MAUI: khoá chính và khoá trong <see cref="Colors"/> đều là <c>Color</c> (thuộc tính MAUI chủ yếu nhận Color).<br/>
    /// Luôn tham chiếu bằng DynamicResource để đổi Light/Dark lúc chạy.
    /// </remarks>
    public static class ThemeKeys
    {
        /// <summary>Màu nhấn chính (accent).</summary>
        public const string AccentBrush = "AccentBrush";

        /// <summary>Màu nhấn sáng hơn (hover).</summary>
        public const string AccentBrushLight = "AccentBrushLight";

        /// <summary>Màu nhấn đậm hơn (pressed).</summary>
        public const string AccentBrushDark = "AccentBrushDark";

        /// <summary>Màu chữ trên nền màu nhấn.</summary>
        public const string AccentForeground = "AccentForeground";

        /// <summary>Màu chữ mặc định của control.</summary>
        public const string ControlForeground = "ControlForeground";

        /// <summary>Màu chữ phụ (mô tả, biểu tượng mờ).</summary>
        public const string ControlForegroundSecondary = "ControlForegroundSecondary";

        /// <summary>Màu chữ gợi ý (placeholder).</summary>
        public const string ControlPlaceholderForeground = "ControlPlaceholderForeground";

        /// <summary>Nền control.</summary>
        public const string ControlBackground = "ControlBackground";

        /// <summary>Nền control khi rê chuột.</summary>
        public const string ControlBackgroundPointerOver = "ControlBackgroundPointerOver";

        /// <summary>Nền control khi nhấn.</summary>
        public const string ControlBackgroundPressed = "ControlBackgroundPressed";

        /// <summary>Viền control.</summary>
        public const string ControlBorderBrush = "ControlBorderBrush";

        /// <summary>Viền control khi rê chuột.</summary>
        public const string ControlBorderBrushPointerOver = "ControlBorderBrushPointerOver";

        /// <summary>Viền control khi có focus.</summary>
        public const string ControlBorderBrushFocused = "ControlBorderBrushFocused";

        /// <summary>Nền control khi bị vô hiệu.</summary>
        public const string ControlDisabledBackground = "ControlDisabledBackground";

        /// <summary>Chữ control khi bị vô hiệu.</summary>
        public const string ControlDisabledForeground = "ControlDisabledForeground";

        /// <summary>Viền control khi bị vô hiệu.</summary>
        public const string ControlDisabledBorderBrush = "ControlDisabledBorderBrush";

        /// <summary>Nền cửa sổ / trang.</summary>
        public const string WindowBackground = "WindowBackground";

        /// <summary>Chữ mặc định của cửa sổ / trang.</summary>
        public const string WindowForeground = "WindowForeground";

        /// <summary>Viền cửa sổ.</summary>
        public const string WindowBorderBrush = "WindowBorderBrush";

        /// <summary>Nền thanh tiêu đề.</summary>
        public const string TitleBarBackground = "TitleBarBackground";

        /// <summary>Nền vùng chứa thanh tiêu đề.</summary>
        public const string TitleBarAreaBackground = "TitleBarAreaBackground";

        /// <summary>Lớp phủ mờ phía sau hộp thoại.</summary>
        public const string OverlayBrush = "OverlayBrush";

        /// <summary>Nền popup / menu.</summary>
        public const string PopupBackground = "PopupBackground";

        /// <summary>Viền popup / menu.</summary>
        public const string PopupBorderBrush = "PopupBorderBrush";

        /// <summary>Đường kẻ phân cách.</summary>
        public const string SeparatorBrush = "SeparatorBrush";

        /// <summary>Màu thông tin (ControlAppearance.Info).</summary>
        public const string InfoBrush = "InfoBrush";

        /// <summary>Màu thành công (ControlAppearance.Success).</summary>
        public const string SuccessBrush = "SuccessBrush";

        /// <summary>Màu cảnh báo (ControlAppearance.Caution).</summary>
        public const string CautionBrush = "CautionBrush";

        /// <summary>Màu nguy hiểm (ControlAppearance.Danger).</summary>
        public const string DangerBrush = "DangerBrush";

        /// <summary>Bo góc chuẩn của control (CornerRadius; MAUI: double).</summary>
        public const string ControlCornerRadius = "ControlCornerRadius";

        /// <summary>Độ dày viền chuẩn của control (Thickness; MAUI: double).</summary>
        public const string ControlBorderThickness = "ControlBorderThickness";

        /// <summary>Khoảng đệm chuẩn của control (Thickness).</summary>
        public const string ControlPadding = "ControlPadding";

        /// <summary>Cỡ chữ chuẩn của control (double).</summary>
        public const string ControlFontSize = "ControlFontSize";

        /// <summary>
        /// Tên khoá kiểu <c>Color</c> tương ứng với từng khoá màu ở trên
        /// (quy tắc: "Brush" đổi thành "Color", nếu không có "Brush" thì thêm hậu tố "Color").
        /// </summary>
        public static class Colors
        {
            /// <summary>Kiểu Color của <see cref="ThemeKeys.AccentBrush"/>.</summary>
            public const string AccentBrush = "AccentColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.AccentBrushLight"/>.</summary>
            public const string AccentBrushLight = "AccentColorLight";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.AccentBrushDark"/>.</summary>
            public const string AccentBrushDark = "AccentColorDark";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.AccentForeground"/>.</summary>
            public const string AccentForeground = "AccentForegroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlForeground"/>.</summary>
            public const string ControlForeground = "ControlForegroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlForegroundSecondary"/>.</summary>
            public const string ControlForegroundSecondary = "ControlForegroundSecondaryColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlPlaceholderForeground"/>.</summary>
            public const string ControlPlaceholderForeground = "ControlPlaceholderForegroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBackground"/>.</summary>
            public const string ControlBackground = "ControlBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBackgroundPointerOver"/>.</summary>
            public const string ControlBackgroundPointerOver = "ControlBackgroundPointerOverColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBackgroundPressed"/>.</summary>
            public const string ControlBackgroundPressed = "ControlBackgroundPressedColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBorderBrush"/>.</summary>
            public const string ControlBorderBrush = "ControlBorderColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBorderBrushPointerOver"/>.</summary>
            public const string ControlBorderBrushPointerOver = "ControlBorderColorPointerOver";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlBorderBrushFocused"/>.</summary>
            public const string ControlBorderBrushFocused = "ControlBorderColorFocused";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlDisabledBackground"/>.</summary>
            public const string ControlDisabledBackground = "ControlDisabledBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlDisabledForeground"/>.</summary>
            public const string ControlDisabledForeground = "ControlDisabledForegroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.ControlDisabledBorderBrush"/>.</summary>
            public const string ControlDisabledBorderBrush = "ControlDisabledBorderColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.WindowBackground"/>.</summary>
            public const string WindowBackground = "WindowBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.WindowForeground"/>.</summary>
            public const string WindowForeground = "WindowForegroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.WindowBorderBrush"/>.</summary>
            public const string WindowBorderBrush = "WindowBorderColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.TitleBarBackground"/>.</summary>
            public const string TitleBarBackground = "TitleBarBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.TitleBarAreaBackground"/>.</summary>
            public const string TitleBarAreaBackground = "TitleBarAreaBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.OverlayBrush"/>.</summary>
            public const string OverlayBrush = "OverlayColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.PopupBackground"/>.</summary>
            public const string PopupBackground = "PopupBackgroundColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.PopupBorderBrush"/>.</summary>
            public const string PopupBorderBrush = "PopupBorderColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.SeparatorBrush"/>.</summary>
            public const string SeparatorBrush = "SeparatorColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.InfoBrush"/>.</summary>
            public const string InfoBrush = "InfoColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.SuccessBrush"/>.</summary>
            public const string SuccessBrush = "SuccessColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.CautionBrush"/>.</summary>
            public const string CautionBrush = "CautionColor";

            /// <summary>Kiểu Color của <see cref="ThemeKeys.DangerBrush"/>.</summary>
            public const string DangerBrush = "DangerColor";
        }

        /// <summary>
        /// Danh sách mọi khoá màu chính (để kiểm tra một bộ màu có đủ khoá hay không).
        /// </summary>
        public static IReadOnlyList<string> AllColorKeys { get; } = new[]
        {
            AccentBrush,
            AccentBrushLight,
            AccentBrushDark,
            AccentForeground,
            ControlForeground,
            ControlForegroundSecondary,
            ControlPlaceholderForeground,
            ControlBackground,
            ControlBackgroundPointerOver,
            ControlBackgroundPressed,
            ControlBorderBrush,
            ControlBorderBrushPointerOver,
            ControlBorderBrushFocused,
            ControlDisabledBackground,
            ControlDisabledForeground,
            ControlDisabledBorderBrush,
            WindowBackground,
            WindowForeground,
            WindowBorderBrush,
            TitleBarBackground,
            TitleBarAreaBackground,
            OverlayBrush,
            PopupBackground,
            PopupBorderBrush,
            SeparatorBrush,
            InfoBrush,
            SuccessBrush,
            CautionBrush,
            DangerBrush,
        };
    }
}
