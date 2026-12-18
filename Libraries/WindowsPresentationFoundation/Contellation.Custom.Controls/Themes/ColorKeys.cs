// Thêm (pt56u - bảng màu chuẩn). Danh sách khoá ở đây phải khớp ba file Themes/Theme.Light/Dark/HighContrast.xaml: thêm/bớt màu thì sửa cả bốn file.
// Lý do có lớp này: code C# (ThemeManager.SetColor, ứng dụng) cần tên khoá màu dạng hằng để không gõ sai chuỗi,
// và cần bảng "khoá mới → khoá cũ" để khi đổi màu tuỳ biến thì các khoá cũ (obsolete) cũng đổi theo.
namespace Contellation.Custom.Themes
{
    /// <summary>
    /// Tên các khoá màu chuẩn của Contellation (bảng màu trong <c>Themes/Theme.*.xaml</c>).
    /// </summary>
    /// <remarks>
    /// <para>Hằng ở đây là <b>tên gốc</b> (ví dụ <c>"C_TextPrimary"</c>). Khoá thật trong XAML có hậu tố:
    /// <c>C_TextPrimaryColor</c> (Color) và <c>C_TextPrimaryBrush</c> (SolidColorBrush); dùng <see cref="BrushKey"/>/<see cref="ColorKey"/> để ghép.</para>
    /// <para><c>C_</c> = màu đặc (alpha FF); <c>Col_</c> = màu pha (có alpha).</para>
    /// </remarks>
    public static class ColorKeys
    {
        /// <summary>Hậu tố khoá SolidColorBrush.</summary>
        public const string BrushSuffix = "Brush";
        /// <summary>Hậu tố khoá Color.</summary>
        public const string ColorSuffix = "Color";
        /// <summary>Tiền tố màu đặc.</summary>
        public const string SolidPrefix = "C_";
        /// <summary>Tiền tố màu pha (có alpha).</summary>
        public const string BlendPrefix = "Col_";

        // ===== Nền / bề mặt =====
        /// <summary>Nền cửa sổ / ứng dụng (<c>C_WindowBackgroundColor</c> / <c>C_WindowBackgroundBrush</c>).</summary>
        public const string WindowBackground = "C_WindowBackground";
        /// <summary>Nền control (TextBox, Button, ComboBox...) (<c>C_SurfaceBackgroundColor</c> / <c>C_SurfaceBackgroundBrush</c>).</summary>
        public const string SurfaceBackground = "C_SurfaceBackground";
        /// <summary>Nền control khi rê chuột (<c>C_SurfaceHoverColor</c> / <c>C_SurfaceHoverBrush</c>).</summary>
        public const string SurfaceHover = "C_SurfaceHover";
        /// <summary>Nền control khi nhấn (<c>C_SurfacePressedColor</c> / <c>C_SurfacePressedBrush</c>).</summary>
        public const string SurfacePressed = "C_SurfacePressed";
        /// <summary>Nền phụ (Snackbar, popup ComboBox, rãnh cuộn) (<c>C_SurfaceAltColor</c> / <c>C_SurfaceAltBrush</c>).</summary>
        public const string SurfaceAlt = "C_SurfaceAlt";
        /// <summary>Nền popup / menu / flyout (<c>C_PopupBackgroundColor</c> / <c>C_PopupBackgroundBrush</c>).</summary>
        public const string PopupBackground = "C_PopupBackground";
        /// <summary>Nền thanh tiêu đề (<c>C_TitleBarBackgroundColor</c> / <c>C_TitleBarBackgroundBrush</c>).</summary>
        public const string TitleBarBackground = "C_TitleBarBackground";
        /// <summary>Nền vùng thanh tiêu đề mở rộng (<c>C_TitleBarAreaBackgroundColor</c> / <c>C_TitleBarAreaBackgroundBrush</c>).</summary>
        public const string TitleBarAreaBackground = "C_TitleBarAreaBackground";
        /// <summary>Nền control bị vô hiệu (<c>C_DisabledBackgroundColor</c> / <c>C_DisabledBackgroundBrush</c>).</summary>
        public const string DisabledBackground = "C_DisabledBackground";
        /// <summary>Nền đảo màu (ToolTip, nút link khi rê) (<c>C_InverseBackgroundColor</c> / <c>C_InverseBackgroundBrush</c>).</summary>
        public const string InverseBackground = "C_InverseBackground";

        // ===== Chữ =====
        /// <summary>Chữ chính (<c>C_TextPrimaryColor</c> / <c>C_TextPrimaryBrush</c>).</summary>
        public const string TextPrimary = "C_TextPrimary";
        /// <summary>Chữ phụ / mô tả / icon phụ (<c>C_TextSecondaryColor</c> / <c>C_TextSecondaryBrush</c>).</summary>
        public const string TextSecondary = "C_TextSecondary";
        /// <summary>Chữ gợi ý (placeholder, watermark) (<c>C_TextTertiaryColor</c> / <c>C_TextTertiaryBrush</c>).</summary>
        public const string TextTertiary = "C_TextTertiary";
        /// <summary>Chữ khi bị vô hiệu (<c>C_TextDisabledColor</c> / <c>C_TextDisabledBrush</c>).</summary>
        public const string TextDisabled = "C_TextDisabled";
        /// <summary>Chữ/icon trên nền màu nhấn hoặc nền trạng thái (<c>C_TextOnAccentColor</c> / <c>C_TextOnAccentBrush</c>).</summary>
        public const string TextOnAccent = "C_TextOnAccent";
        /// <summary>Chữ trên nền đảo màu (<c>C_InverseTextColor</c> / <c>C_InverseTextBrush</c>).</summary>
        public const string InverseText = "C_InverseText";
        /// <summary>Liên kết (<c>C_LinkColor</c> / <c>C_LinkBrush</c>).</summary>
        public const string Link = "C_Link";

        // ===== Viền / đường kẻ =====
        /// <summary>Viền control (<c>C_BorderColor</c> / <c>C_BorderBrush</c>).</summary>
        public const string Border = "C_Border";
        /// <summary>Viền đậm (CheckBox, RadioButton, rãnh Slider) (<c>C_BorderStrongColor</c> / <c>C_BorderStrongBrush</c>).</summary>
        public const string BorderStrong = "C_BorderStrong";
        /// <summary>Viền khi bị vô hiệu (<c>C_BorderDisabledColor</c> / <c>C_BorderDisabledBrush</c>).</summary>
        public const string BorderDisabled = "C_BorderDisabled";
        /// <summary>Đường kẻ phân cách (<c>C_SeparatorColor</c> / <c>C_SeparatorBrush</c>).</summary>
        public const string Separator = "C_Separator";
        /// <summary>Viền cửa sổ (<c>C_WindowBorderColor</c> / <c>C_WindowBorderBrush</c>).</summary>
        public const string WindowBorder = "C_WindowBorder";
        /// <summary>Khung focus bàn phím (<c>C_FocusIndicatorColor</c> / <c>C_FocusIndicatorBrush</c>).</summary>
        public const string FocusIndicator = "C_FocusIndicator";

        // ===== Màu nhấn =====
        /// <summary>Màu nhấn (<c>C_AccentColor</c> / <c>C_AccentBrush</c>).</summary>
        public const string Accent = "C_Accent";
        /// <summary>Màu nhấn khi rê chuột (<c>C_AccentHoverColor</c> / <c>C_AccentHoverBrush</c>).</summary>
        public const string AccentHover = "C_AccentHover";
        /// <summary>Màu nhấn khi nhấn (<c>C_AccentPressedColor</c> / <c>C_AccentPressedBrush</c>).</summary>
        public const string AccentPressed = "C_AccentPressed";
        /// <summary>Màu nhấn sáng (<c>C_AccentLightColor</c> / <c>C_AccentLightBrush</c>).</summary>
        public const string AccentLight = "C_AccentLight";
        /// <summary>Màu nhấn tối (<c>C_AccentDarkColor</c> / <c>C_AccentDarkBrush</c>).</summary>
        public const string AccentDark = "C_AccentDark";
        /// <summary>Màu nhấn pha 15% (nền item được chọn nhẹ) (<c>Col_AccentSubtleColor</c> / <c>Col_AccentSubtleBrush</c>).</summary>
        public const string AccentSubtle = "Col_AccentSubtle";
        /// <summary>Màu nhấn pha 40% (dải chọn, hiệu ứng) (<c>Col_AccentMediumColor</c> / <c>Col_AccentMediumBrush</c>).</summary>
        public const string AccentMedium = "Col_AccentMedium";

        // ===== Trạng thái =====
        /// <summary>Thành công (<c>C_SuccessColor</c> / <c>C_SuccessBrush</c>).</summary>
        public const string Success = "C_Success";
        /// <summary>Thông tin (<c>C_InfoColor</c> / <c>C_InfoBrush</c>).</summary>
        public const string Info = "C_Info";
        /// <summary>Cảnh báo (khoá cũ: Caution) (<c>C_WarningColor</c> / <c>C_WarningBrush</c>).</summary>
        public const string Warning = "C_Warning";
        /// <summary>Lỗi (khoá cũ: Danger) (<c>C_ErrorColor</c> / <c>C_ErrorBrush</c>).</summary>
        public const string Error = "C_Error";
        /// <summary>Nền nhạt cho thông báo thành công (<c>Col_SuccessSubtleColor</c> / <c>Col_SuccessSubtleBrush</c>).</summary>
        public const string SuccessSubtle = "Col_SuccessSubtle";
        /// <summary>Nền nhạt cho thông báo thông tin (<c>Col_InfoSubtleColor</c> / <c>Col_InfoSubtleBrush</c>).</summary>
        public const string InfoSubtle = "Col_InfoSubtle";
        /// <summary>Nền nhạt cho cảnh báo (<c>Col_WarningSubtleColor</c> / <c>Col_WarningSubtleBrush</c>).</summary>
        public const string WarningSubtle = "Col_WarningSubtle";
        /// <summary>Nền nhạt cho lỗi (<c>Col_ErrorSubtleColor</c> / <c>Col_ErrorSubtleBrush</c>).</summary>
        public const string ErrorSubtle = "Col_ErrorSubtle";

        // ===== Vùng chọn =====
        /// <summary>Nền vùng chọn (<c>C_SelectionBackgroundColor</c> / <c>C_SelectionBackgroundBrush</c>).</summary>
        public const string SelectionBackground = "C_SelectionBackground";
        /// <summary>Chữ trong vùng chọn (<c>C_SelectionTextColor</c> / <c>C_SelectionTextBrush</c>).</summary>
        public const string SelectionText = "C_SelectionText";
        /// <summary>Vùng chọn pha 25% (<c>Col_SelectionHighlightColor</c> / <c>Col_SelectionHighlightBrush</c>).</summary>
        public const string SelectionHighlight = "Col_SelectionHighlight";

        // ===== Hiệu ứng =====
        /// <summary>Màu bóng đổ (DropShadowEffect, độ mờ đặt bằng Opacity) (<c>C_ShadowColor</c> / <c>C_ShadowBrush</c>).</summary>
        public const string Shadow = "C_Shadow";

        // ===== Cố định (không theo Light/Dark) =====
        /// <summary>Trắng cố định (chữ của Appearance=Dark) (<c>C_StaticWhiteColor</c> / <c>C_StaticWhiteBrush</c>).</summary>
        public const string StaticWhite = "C_StaticWhite";
        /// <summary>Đen cố định (chữ của Appearance=Light) (<c>C_StaticBlackColor</c> / <c>C_StaticBlackBrush</c>).</summary>
        public const string StaticBlack = "C_StaticBlack";
        /// <summary>Nền Button Appearance=Dark (<c>Col_StaticDarkFillColor</c> / <c>Col_StaticDarkFillBrush</c>).</summary>
        public const string StaticDarkFill = "Col_StaticDarkFill";
        /// <summary>Nền Button Appearance=Dark khi rê (<c>Col_StaticDarkFillHoverColor</c> / <c>Col_StaticDarkFillHoverBrush</c>).</summary>
        public const string StaticDarkFillHover = "Col_StaticDarkFillHover";
        /// <summary>Nền Button Appearance=Dark khi nhấn (<c>Col_StaticDarkFillPressedColor</c> / <c>Col_StaticDarkFillPressedBrush</c>).</summary>
        public const string StaticDarkFillPressed = "Col_StaticDarkFillPressed";
        /// <summary>Chữ Button Appearance=Dark khi nhấn (<c>Col_StaticDarkTextPressedColor</c> / <c>Col_StaticDarkTextPressedBrush</c>).</summary>
        public const string StaticDarkTextPressed = "Col_StaticDarkTextPressed";
        /// <summary>Nền Button Appearance=Light (<c>Col_StaticLightFillColor</c> / <c>Col_StaticLightFillBrush</c>).</summary>
        public const string StaticLightFill = "Col_StaticLightFill";
        /// <summary>Nền Button Appearance=Light khi rê/nhấn (<c>Col_StaticLightFillHoverColor</c> / <c>Col_StaticLightFillHoverBrush</c>).</summary>
        public const string StaticLightFillHover = "Col_StaticLightFillHover";
        /// <summary>Chữ Button Appearance=Light khi nhấn (<c>Col_StaticLightTextPressedColor</c> / <c>Col_StaticLightTextPressedBrush</c>).</summary>
        public const string StaticLightTextPressed = "Col_StaticLightTextPressed";

        // ===== Lớp phủ tô (pha alpha) =====
        /// <summary>Trong suốt nhưng vẫn nhận chuột (hit-test) (<c>Col_TransparentColor</c> / <c>Col_TransparentBrush</c>).</summary>
        public const string Transparent = "Col_Transparent";
        /// <summary>Lớp phủ che nội dung (dialog, loading) (<c>Col_OverlayColor</c> / <c>Col_OverlayBrush</c>).</summary>
        public const string Overlay = "Col_Overlay";
        /// <summary>Tô nhẹ (nền item trong suốt, nút trong suốt) (<c>Col_FillSubtleColor</c> / <c>Col_FillSubtleBrush</c>).</summary>
        public const string FillSubtle = "Col_FillSubtle";
        /// <summary>Tô khi rê chuột lên item trong suốt (<c>Col_FillHoverColor</c> / <c>Col_FillHoverBrush</c>).</summary>
        public const string FillHover = "Col_FillHover";
        /// <summary>Tô khi nhấn item trong suốt (<c>Col_FillPressedColor</c> / <c>Col_FillPressedBrush</c>).</summary>
        public const string FillPressed = "Col_FillPressed";
        /// <summary>Tô đậm (thanh cuộn, mũi tên cuộn) (<c>Col_FillStrongColor</c> / <c>Col_FillStrongBrush</c>).</summary>
        public const string FillStrong = "Col_FillStrong";

        // ===== Lớp bề mặt bán trong suốt =====
        /// <summary>Lớp bề mặt (Card, ToggleButton, ComboBox, StatusBar) (<c>Col_LayerColor</c> / <c>Col_LayerBrush</c>).</summary>
        public const string Layer = "Col_Layer";
        /// <summary>Lớp bề mặt khi rê chuột (<c>Col_LayerHoverColor</c> / <c>Col_LayerHoverBrush</c>).</summary>
        public const string LayerHover = "Col_LayerHover";
        /// <summary>Lớp bề mặt khi nhấn / bị vô hiệu (<c>Col_LayerPressedColor</c> / <c>Col_LayerPressedBrush</c>).</summary>
        public const string LayerPressed = "Col_LayerPressed";

        // ===== Viền pha alpha =====
        /// <summary>Viền mờ (Card, Snackbar, nút) (<c>Col_StrokeSubtleColor</c> / <c>Col_StrokeSubtleBrush</c>).</summary>
        public const string StrokeSubtle = "Col_StrokeSubtle";
        /// <summary>Viền thường (ToolTip, popup) (<c>Col_StrokeDefaultColor</c> / <c>Col_StrokeDefaultBrush</c>).</summary>
        public const string StrokeDefault = "Col_StrokeDefault";
        /// <summary>Viền đậm pha alpha (<c>Col_StrokeStrongColor</c> / <c>Col_StrokeStrongBrush</c>).</summary>
        public const string StrokeStrong = "Col_StrokeStrong";

        /// <summary>Tất cả tên gốc của bảng màu, theo thứ tự nhóm.</summary>
        public static IReadOnlyList<string> All { get; } = new[]
        {
            "C_WindowBackground",
            "C_SurfaceBackground",
            "C_SurfaceHover",
            "C_SurfacePressed",
            "C_SurfaceAlt",
            "C_PopupBackground",
            "C_TitleBarBackground",
            "C_TitleBarAreaBackground",
            "C_DisabledBackground",
            "C_InverseBackground",
            "C_TextPrimary",
            "C_TextSecondary",
            "C_TextTertiary",
            "C_TextDisabled",
            "C_TextOnAccent",
            "C_InverseText",
            "C_Link",
            "C_Border",
            "C_BorderStrong",
            "C_BorderDisabled",
            "C_Separator",
            "C_WindowBorder",
            "C_FocusIndicator",
            "C_Accent",
            "C_AccentHover",
            "C_AccentPressed",
            "C_AccentLight",
            "C_AccentDark",
            "C_Success",
            "C_Info",
            "C_Warning",
            "C_Error",
            "C_SelectionBackground",
            "C_SelectionText",
            "C_Shadow",
            "C_StaticWhite",
            "C_StaticBlack",
            "Col_Transparent",
            "Col_Overlay",
            "Col_FillSubtle",
            "Col_FillHover",
            "Col_FillPressed",
            "Col_FillStrong",
            "Col_Layer",
            "Col_LayerHover",
            "Col_LayerPressed",
            "Col_StrokeSubtle",
            "Col_StrokeDefault",
            "Col_StrokeStrong",
            "Col_AccentSubtle",
            "Col_AccentMedium",
            "Col_SuccessSubtle",
            "Col_InfoSubtle",
            "Col_WarningSubtle",
            "Col_ErrorSubtle",
            "Col_SelectionHighlight",
            "Col_StaticDarkFill",
            "Col_StaticDarkFillHover",
            "Col_StaticDarkFillPressed",
            "Col_StaticDarkTextPressed",
            "Col_StaticLightFill",
            "Col_StaticLightFillHover",
            "Col_StaticLightTextPressed",
        };

        /// <summary>Ghép khoá SolidColorBrush từ tên gốc (chấp nhận cả khoá đã có hậu tố).</summary>
        public static string BrushKey(string key) => Normalize(key) + BrushSuffix;

        /// <summary>Ghép khoá Color từ tên gốc (chấp nhận cả khoá đã có hậu tố).</summary>
        public static string ColorKey(string key) => Normalize(key) + ColorSuffix;

        /// <summary><c>true</c> nếu là màu pha (<c>Col_</c>).</summary>
        public static bool IsBlend(string key) => key is not null && key.StartsWith(BlendPrefix, StringComparison.Ordinal);

        /// <summary>
        /// Đưa khoá về tên gốc: bỏ hậu tố Color/Brush; khoá cũ (obsolete) được dịch sang khoá mới.
        /// Trả về chính chuỗi đó nếu không nhận ra (ThemeManager sẽ báo lỗi).
        /// </summary>
        public static string Normalize(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) { throw new ArgumentException("Khoá màu rỗng.", nameof(key)); }
            if (_baseSet.Contains(key)) { return key; }
            if (LegacyToNew.TryGetValue(key, out string? mapped)) { return mapped; }
            foreach (string suffix in new[] { BrushSuffix, ColorSuffix })
            {
                if (key.EndsWith(suffix, StringComparison.Ordinal))
                {
                    string trimmed = key.Substring(0, key.Length - suffix.Length);
                    if (_baseSet.Contains(trimmed)) { return trimmed; }
                }
            }
            return key;
        }

        /// <summary><c>true</c> nếu <paramref name="key"/> (tên gốc, khoá có hậu tố hoặc khoá cũ) thuộc bảng màu.</summary>
        public static bool IsKnown(string key) => !string.IsNullOrWhiteSpace(key) && _baseSet.Contains(Normalize(key));

        // Tập tên gốc để tra nhanh trong Normalize/IsKnown (trường private static đặt _camelCase theo CODING_CONVENTIONS).
        private static readonly HashSet<string> _baseSet = new(All, StringComparer.Ordinal);

        /// <summary>Khoá cũ (obsolete) → tên gốc mới. Dùng để dịch khoá cũ trong <see cref="Normalize"/> và ColorScheme cũ.</summary>
        internal static readonly IReadOnlyDictionary<string, string> LegacyToNew = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AccentColor"] = "C_Accent",
            ["AccentBrush"] = "C_Accent",
            ["AccentColorLight"] = "C_AccentLight",
            ["AccentBrushLight"] = "C_AccentLight",
            ["AccentColorDark"] = "C_AccentDark",
            ["AccentBrushDark"] = "C_AccentDark",
            ["AccentForegroundColor"] = "C_TextOnAccent",
            ["AccentForeground"] = "C_TextOnAccent",
            ["ControlForegroundColor"] = "C_TextPrimary",
            ["ControlForeground"] = "C_TextPrimary",
            ["ControlForegroundSecondaryColor"] = "C_TextSecondary",
            ["ControlForegroundSecondary"] = "C_TextSecondary",
            ["ControlPlaceholderForegroundColor"] = "C_TextTertiary",
            ["ControlPlaceholderForeground"] = "C_TextTertiary",
            ["ControlBackgroundColor"] = "C_SurfaceBackground",
            ["ControlBackground"] = "C_SurfaceBackground",
            ["ControlBackgroundPointerOverColor"] = "C_SurfaceHover",
            ["ControlBackgroundPointerOver"] = "C_SurfaceHover",
            ["ControlBackgroundPressedColor"] = "C_SurfacePressed",
            ["ControlBackgroundPressed"] = "C_SurfacePressed",
            ["ControlBorderColor"] = "C_Border",
            ["ControlBorderBrush"] = "C_Border",
            ["ControlBorderColorPointerOver"] = "C_Accent",
            ["ControlBorderBrushPointerOver"] = "C_Accent",
            ["ControlBorderColorFocused"] = "C_Accent",
            ["ControlBorderBrushFocused"] = "C_Accent",
            ["ControlDisabledBackgroundColor"] = "C_DisabledBackground",
            ["ControlDisabledBackground"] = "C_DisabledBackground",
            ["ControlDisabledForegroundColor"] = "C_TextDisabled",
            ["ControlDisabledForeground"] = "C_TextDisabled",
            ["ControlDisabledBorderColor"] = "C_BorderDisabled",
            ["ControlDisabledBorderBrush"] = "C_BorderDisabled",
            ["WindowBackgroundColor"] = "C_WindowBackground",
            ["WindowBackground"] = "C_WindowBackground",
            ["WindowForegroundColor"] = "C_TextPrimary",
            ["WindowForeground"] = "C_TextPrimary",
            ["WindowBorderColor"] = "C_WindowBorder",
            ["WindowBorderBrush"] = "C_WindowBorder",
            ["TitleBarBackgroundColor"] = "C_TitleBarBackground",
            ["TitleBarBackground"] = "C_TitleBarBackground",
            ["TitleBarAreaBackgroundColor"] = "C_TitleBarAreaBackground",
            ["TitleBarAreaBackground"] = "C_TitleBarAreaBackground",
            ["OverlayColor"] = "Col_Overlay",
            ["OverlayBrush"] = "Col_Overlay",
            ["PopupBackgroundColor"] = "C_PopupBackground",
            ["PopupBackground"] = "C_PopupBackground",
            ["PopupBorderColor"] = "Col_StrokeDefault",
            ["PopupBorderBrush"] = "Col_StrokeDefault",
            ["SeparatorColor"] = "C_Separator",
            ["SeparatorBrush"] = "C_Separator",
            ["InfoColor"] = "C_Info",
            ["InfoBrush"] = "C_Info",
            ["SuccessColor"] = "C_Success",
            ["SuccessBrush"] = "C_Success",
            ["CautionColor"] = "C_Warning",
            ["CautionBrush"] = "C_Warning",
            ["DangerColor"] = "C_Error",
            ["DangerBrush"] = "C_Error",
            ["ControlHighlightBackgroundColor"] = "Col_FillHover",
            ["ControlHighlightBackground"] = "Col_FillHover",
            ["ControlSelectionColor"] = "C_SelectionBackground",
            ["ControlSelectionBrush"] = "C_SelectionBackground",
            ["ControlSelectionForegroundColor"] = "C_SelectionText",
            ["ControlSelectionForeground"] = "C_SelectionText",
            ["ControlBorderColorStrong"] = "C_BorderStrong",
            ["ControlBorderBrushStrong"] = "C_BorderStrong",
            ["ControlFocusIndicatorColor"] = "C_FocusIndicator",
            ["ControlFocusIndicatorBrush"] = "C_FocusIndicator",
            ["ControlSubtleBackgroundColor"] = "Col_FillSubtle",
            ["ControlSubtleBackground"] = "Col_FillSubtle",
            ["DataGridBorderColor"] = "C_BorderStrong",
            ["DataGridBorderBrush"] = "C_BorderStrong",
            ["DataGridRowAccentColor"] = "C_Accent",
            ["DataGridRowAccent"] = "C_Accent",
            ["DataGridRowAccentDarkColor"] = "C_AccentPressed",
            ["DataGridRowAccentDark"] = "C_AccentPressed",
            ["DataGridRowAccentHoverColor"] = "C_AccentHover",
            ["DataGridRowAccentHover"] = "C_AccentHover",
            ["DataGridRowSelectedStartColor"] = "Col_AccentMedium",
            ["DataGridRowSelectedStart"] = "Col_AccentMedium",
            ["DataGridRowSelectedEndColor"] = "C_AccentPressed",
            ["DataGridRowSelectedEnd"] = "C_AccentPressed",
            ["MouseOverBorderBrush"] = "C_Accent",
            ["MouseOverBackgroundBrush"] = "C_SurfaceHover",
            ["DisabledBackgroundBrush"] = "C_DisabledBackground",
            ["DisabledForegroundBrush"] = "C_TextDisabled",
            ["DisabledBorderBrush"] = "C_BorderDisabled",
            ["DefaultBorderBrush"] = "C_Border",
            ["BackgroundBrushShare"] = "C_SurfaceBackground",
            ["MaskedPromptBrush"] = "C_TextTertiary",
            ["DarkOpacityBrush"] = "Col_Overlay",
            ["PrimaryBrush"] = "C_Accent",
            ["SecondaryBorderBrush"] = "C_Accent",
            ["MessageBoxForeground"] = "C_TextPrimary",
            ["ControlLightColor"] = "C_PopupBackground",
            ["ControlMediumColor"] = "C_AccentLight",
            ["ControlDarkColor"] = "C_AccentDark",
            ["ControlMouseOverColor"] = "C_AccentHover",
            ["ControlPressedColor"] = "C_AccentPressed",
            ["GlyphColor"] = "C_TextSecondary",
            ["C_0FFFFFFF"] = "Col_FillSubtle",
            ["ControlFillColorDefault"] = "Col_FillSubtle",
            ["ControlFillColorDefaultBrush"] = "Col_FillSubtle",
            ["C_66757575"] = "Col_StrokeDefault",
            ["Col_66757575"] = "Col_StrokeDefault",
            ["C_77000000"] = "Col_FillStrong",
            ["Col_77000000"] = "Col_FillStrong",
            ["C_808080"] = "C_BorderStrong",
            ["Col_808080"] = "C_BorderStrong",
            ["C_8BFFFFFF"] = "Col_FillStrong",
            ["Col_8BFFFFFF"] = "Col_FillStrong",
            ["C_B31E1E1E"] = "Col_Overlay",
            ["Col_80000000"] = "Col_Overlay",
            ["C_80b9ee"] = "C_AccentHover",
            ["Col_80b9ee"] = "C_AccentHover",
            ["C_FFFFFF"] = "C_TextOnAccent",
            ["Col_FFFFFF"] = "C_TextOnAccent",
            ["C_2D3236"] = "C_InverseBackground",
            ["Col_2D3236"] = "C_InverseBackground",
            ["C_212D3B"] = "C_Accent",
            ["Col_212D3B"] = "C_Accent",
            ["C_2B2B2B"] = "C_TextPrimary",
            ["Col_2B2B2B"] = "C_TextPrimary",
            ["C_A6A6A6"] = "C_TextSecondary",
            ["Col_A6A6A6"] = "C_TextSecondary",
            ["C_000000"] = "C_TextPrimary",
            ["Col_000000"] = "C_TextPrimary",
            ["C_87FFFFFF"] = "C_FocusIndicator",
            ["Col_87FFFFFF"] = "C_FocusIndicator",
            ["KeyboardFocusBorderColor"] = "C_FocusIndicator",
            ["KeyboardFocusBorderColorBrush"] = "C_FocusIndicator",
            ["C_FF9800"] = "C_Warning",
            ["Col_FF9800"] = "C_Warning",
            ["C_4CAF50"] = "C_Success",
            ["Col_4CAF50"] = "C_Success",
            ["C_F44336"] = "C_Error",
            ["Col_F44336"] = "C_Error",
            ["C_03A9F4"] = "C_Info",
            ["Col_03A9F4"] = "C_Info",
            ["C_BE000000"] = "C_TextSecondary",
            ["Col_BE000000"] = "C_TextSecondary",
            ["C_F3FFFFFF"] = "C_SurfaceBackground",
            ["Col_F3FFFFFF"] = "C_SurfaceBackground",
            ["C_B3FFFFFF"] = "Col_Layer",
            ["Col_B3FFFFFF"] = "Col_Layer",
            ["C_62000000"] = "Col_FillStrong",
            ["Col_62000000"] = "Col_FillStrong",
            ["C_52000000"] = "Col_FillStrong",
            ["Col_52000000"] = "Col_FillStrong",
            ["C_72000000"] = "Col_FillStrong",
            ["Col_72000000"] = "Col_FillStrong",
            ["C_C5FFFFFF"] = "Col_StaticDarkTextPressed",
            ["Col_C5FFFFFF"] = "Col_StaticDarkTextPressed",
            ["C_D6B4FD"] = "C_Accent",
            ["Col_D6B4FD"] = "C_Accent",
            ["C_FFEE32"] = "C_AccentHover",
            ["Col_FFEE32"] = "C_AccentHover",
            ["C_00FFFFFF"] = "Col_Transparent",
            ["Col_00FFFFFF"] = "Col_Transparent",
            ["ControlFillColorTransparentBrush"] = "Col_Transparent",
            ["C_ABCFF2"] = "C_FocusIndicator",
            ["Col_ABCFF2"] = "C_FocusIndicator",
            ["C_559ce4"] = "C_SelectionBackground",
            ["Col_559ce4"] = "C_SelectionBackground",
            ["C_15FFFFFF"] = "Col_FillHover",
            ["Col_15FFFFFF"] = "Col_FillHover",
            ["Col_0BFFFFFF"] = "Col_FillSubtle",
            ["Col_0DFFFFFF"] = "Col_FillSubtle",
            ["Col_0FFFFFFF"] = "Col_FillSubtle",
            ["Col_12FFFFFF"] = "Col_FillSubtle",
            ["Col_19000000"] = "Col_FillPressed",
            ["Col_28FFFFFF"] = "Col_FillPressed",
            ["Col_5DFFFFFF"] = "C_TextDisabled",
            ["Col_0F000000"] = "Col_StrokeSubtle",
            ["Col_5C000000"] = "C_TextDisabled",
            ["Col_9E000000"] = "C_TextSecondary",
            ["Col_E4000000"] = "C_TextPrimary",
            ["Col_80F9F9F9"] = "Col_LayerHover",
            ["Col_4DF9F9F9"] = "Col_LayerPressed",
            ["Col_33000000"] = "Col_StrokeDefault",
            ["Col_37000000"] = "Col_StrokeDefault",
            ["CircleElevationBorderBrush"] = "Col_StrokeDefault",
            ["Col_B6F6F0"] = "C_Accent",
            ["Col_D0D0D0"] = "C_SurfacePressed",
            ["Col_E0E0E0"] = "C_Separator",
            ["Col_F9F9F9"] = "C_SurfaceAlt",
            ["Col_2C2C2C"] = "C_InverseBackground",
            ["Col_06000000"] = "Col_FillSubtle",
            ["Col_09000000"] = "Col_FillSubtle",
            ["Col_18000000"] = "Col_FillPressed",
            ["TextFillColorLightPrimary"] = "C_InverseText",
            ["TextFillColorLightPrimaryBrush"] = "C_InverseText",
            ["TextFillColorLightSecondary"] = "C_InverseText",
            ["TextFillColorLightSecondaryBrush"] = "C_InverseText",
            ["TextFillColorLightTertiary"] = "C_InverseText",
            ["TextFillColorLightTertiaryBrush"] = "C_InverseText",
            ["TextFillColorLightDisabled"] = "C_TextDisabled",
            ["TextFillColorLightDisabledBrush"] = "C_TextDisabled",
            ["TextFillColorLightInverse"] = "C_TextPrimary",
            ["TextFillColorLightInverseBrush"] = "C_TextPrimary",
            ["TextFillColorDarkPrimary"] = "C_TextPrimary",
            ["TextFillColorDarkPrimaryBrush"] = "C_TextPrimary",
            ["TextFillColorDarkSecondary"] = "C_TextSecondary",
            ["TextFillColorDarkSecondaryBrush"] = "C_TextSecondary",
            ["TextFillColorDarkTertiary"] = "C_TextTertiary",
            ["TextFillColorDarkDisabled"] = "C_TextDisabled",
            ["TextFillColorDarkInverse"] = "C_TextOnAccent",
            ["ControlStrongFillColorLight"] = "Col_Layer",
            ["ControlStrongFillColorDark"] = "Col_FillStrong",
            ["SystemAccentColor"] = "C_Accent",
            ["SystemAccentColorSecondary"] = "C_AccentLight",
            ["SystemAccentColorTertiary"] = "C_AccentDark",
            ["SystemColorWindowTextColor"] = "C_TextPrimary",
            ["SystemColorWindowColor"] = "C_WindowBackground",
            ["SystemColorHighlightTextColor"] = "C_SelectionText",
            ["SystemColorHighlightColor"] = "C_SelectionBackground",
            ["SystemColorButtonTextColor"] = "C_TextPrimary",
            ["SystemColorButtonFaceColor"] = "C_SurfaceBackground",
            ["SystemColorHotlightColor"] = "C_Link",
            ["SystemColorGrayTextColor"] = "C_TextDisabled",
            ["ApplicationBackgroundColor"] = "C_WindowBackground",
            ["ButtonBackground"] = "C_SurfaceBackground",
            ["ButtonForeground"] = "C_TextPrimary",
            ["AccentButtonForegroundPointerOver"] = "C_TextOnAccent",
            ["ControlElevationBorderBrush"] = "Col_StrokeSubtle",
            ["ButtonBackgroundPointerOver"] = "C_SurfaceHover",
            ["ButtonBackgroundPressed"] = "C_SurfacePressed",
            ["ButtonForegroundPressed"] = "C_TextSecondary",
            ["ButtonBackgroundDisabled"] = "C_DisabledBackground",
            ["ButtonBorderBrushDisabled"] = "C_BorderDisabled",
            ["ButtonForegroundDisabled"] = "C_TextDisabled",
            ["AccentButtonBackground"] = "C_Accent",
            ["AccentButtonBackgroundPointerOver"] = "C_AccentHover",
            ["AccentButtonBackgroundPressed"] = "C_AccentPressed",
            ["AccentButtonForeground"] = "C_TextOnAccent",
            ["AccentControlElevationBorderBrush"] = "Col_StrokeSubtle",
            ["ScrollBarThumbFill"] = "Col_FillStrong",
            ["ApplicationBackgroundBrush"] = "C_WindowBackground",
        };

        // Khoá cũ kiểu Color (các khoá còn lại là SolidColorBrush). Khai báo TRƯỚC hai bảng alias vì trường static khởi tạo theo thứ tự trong file.
        private static readonly HashSet<string> _legacyColorKeys = new(StringComparer.Ordinal)
        {
            "AccentColor",
            "AccentColorLight",
            "AccentColorDark",
            "AccentForegroundColor",
            "ControlForegroundColor",
            "ControlForegroundSecondaryColor",
            "ControlPlaceholderForegroundColor",
            "ControlBackgroundColor",
            "ControlBackgroundPointerOverColor",
            "ControlBackgroundPressedColor",
            "ControlBorderColor",
            "ControlBorderColorPointerOver",
            "ControlBorderColorFocused",
            "ControlDisabledBackgroundColor",
            "ControlDisabledForegroundColor",
            "ControlDisabledBorderColor",
            "WindowBackgroundColor",
            "WindowForegroundColor",
            "WindowBorderColor",
            "TitleBarBackgroundColor",
            "TitleBarAreaBackgroundColor",
            "OverlayColor",
            "PopupBackgroundColor",
            "PopupBorderColor",
            "SeparatorColor",
            "InfoColor",
            "SuccessColor",
            "CautionColor",
            "DangerColor",
            "ControlHighlightBackgroundColor",
            "ControlSelectionColor",
            "ControlSelectionForegroundColor",
            "ControlBorderColorStrong",
            "ControlFocusIndicatorColor",
            "ControlSubtleBackgroundColor",
            "DataGridBorderColor",
            "DataGridRowAccentColor",
            "DataGridRowAccentDarkColor",
            "DataGridRowAccentHoverColor",
            "DataGridRowSelectedStartColor",
            "DataGridRowSelectedEndColor",
            "ControlLightColor",
            "ControlMediumColor",
            "ControlDarkColor",
            "ControlMouseOverColor",
            "ControlPressedColor",
            "GlyphColor",
            "C_0FFFFFFF",
            "ControlFillColorDefault",
            "C_66757575",
            "C_77000000",
            "C_808080",
            "C_8BFFFFFF",
            "C_B31E1E1E",
            "C_80b9ee",
            "C_FFFFFF",
            "C_2D3236",
            "C_212D3B",
            "C_2B2B2B",
            "C_A6A6A6",
            "C_000000",
            "C_87FFFFFF",
            "KeyboardFocusBorderColor",
            "C_FF9800",
            "C_4CAF50",
            "C_F44336",
            "C_03A9F4",
            "C_BE000000",
            "C_F3FFFFFF",
            "C_B3FFFFFF",
            "C_62000000",
            "C_52000000",
            "C_72000000",
            "C_C5FFFFFF",
            "C_D6B4FD",
            "C_FFEE32",
            "C_00FFFFFF",
            "C_ABCFF2",
            "C_559ce4",
            "C_15FFFFFF",
            "TextFillColorLightPrimary",
            "TextFillColorLightSecondary",
            "TextFillColorLightTertiary",
            "TextFillColorLightDisabled",
            "TextFillColorLightInverse",
            "TextFillColorDarkPrimary",
            "TextFillColorDarkSecondary",
            "TextFillColorDarkTertiary",
            "TextFillColorDarkDisabled",
            "TextFillColorDarkInverse",
            "ControlStrongFillColorLight",
            "ControlStrongFillColorDark",
            "SystemAccentColor",
            "SystemAccentColorSecondary",
            "SystemAccentColorTertiary",
            "SystemColorWindowTextColor",
            "SystemColorWindowColor",
            "SystemColorHighlightTextColor",
            "SystemColorHighlightColor",
            "SystemColorButtonTextColor",
            "SystemColorButtonFaceColor",
            "SystemColorHotlightColor",
            "SystemColorGrayTextColor",
            "ApplicationBackgroundColor",
        };

        /// <summary>Tên gốc mới → danh sách khoá cũ kiểu SolidColorBrush cần cập nhật cùng.</summary>
        internal static readonly IReadOnlyDictionary<string, string[]> LegacyBrushAliases = BuildAliases(isBrush: true);

        /// <summary>Tên gốc mới → danh sách khoá cũ kiểu Color cần cập nhật cùng.</summary>
        internal static readonly IReadOnlyDictionary<string, string[]> LegacyColorAliases = BuildAliases(isBrush: false);

        private static IReadOnlyDictionary<string, string[]> BuildAliases(bool isBrush)
        {
            var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in LegacyToNew)
            {
                if (_legacyColorKeys.Contains(pair.Key) == isBrush) { continue; }
                if (!result.TryGetValue(pair.Value, out List<string>? list)) { result[pair.Value] = list = new List<string>(); }
                list.Add(pair.Key);
            }
            return result.ToDictionary(p => p.Key, p => p.Value.ToArray(), StringComparer.Ordinal);
        }
    }
}
