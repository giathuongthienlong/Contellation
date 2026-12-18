# Themes — bảng màu chuẩn, chủ đề Light / Dark / HighContrast / Theo Windows và màu tuỳ biến

Thư viện dùng **một bảng màu chuẩn duy nhất** cho mọi style/template. Bảng màu có ba bản: `Theme.Light.xaml`, `Theme.Dark.xaml`, `Theme.HighContrast.xaml` (cùng tập khoá). `ThemeManager` chọn bản theo chế độ, có thể **theo Windows**, và cho phép ứng dụng **tự đổi màu** lúc chạy.

## 1. Đổi chủ đề

```csharp
using Contellation.Custom.Themes;
using Contellation.Custom.Enums.Control; // ThemeMode, ApplicationTheme

ThemeManager.Apply(ThemeMode.FollowWindows); // Light | Dark | HighContrast | FollowWindows
ThemeManager.Apply(ApplicationTheme.Dark);   // API cũ vẫn dùng được (chọn chủ đề cụ thể = thoát FollowWindows)
ThemeManager.Toggle();                       // Light <-> Dark

ThemeManager.ThemeChanged += (_, theme) => Debug.WriteLine($"Đang hiển thị: {theme}");
ApplicationTheme shown = ThemeManager.CurrentTheme; // chủ đề đang hiển thị
ThemeMode mode = ThemeManager.CurrentMode;          // chế độ đã chọn
ApplicationTheme windows = ThemeManager.GetSystemTheme(); // Windows đang dùng gì
```

| Chế độ | Hành vi |
|---|---|
| `Light` / `Dark` | Luôn dùng bản đó. |
| `HighContrast` | Màu lấy từ bảng tương phản cao của Windows (`SystemColors`). Đổi bảng tương phản cao trong Windows thì tự nạp lại. |
| `FollowWindows` | Bật tương phản cao của Windows → `HighContrast`; nếu không thì theo **Settings → Personalization → Colors → Choose your default app mode** (registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`). Người dùng đổi cài đặt Windows thì ứng dụng đổi theo ngay, không cần khởi động lại. |

Chi tiết `FollowWindows`:

- Theo dõi bằng `SystemEvents.UserPreferenceChanged` (nhóm General/Color/VisualStyle/Accessibility, tức `WM_SETTINGCHANGE`/`WM_SYSCOLORCHANGE`) và `SystemParameters.StaticPropertyChanged` (bật/tắt tương phản cao). Không dùng thư viện ngoài.
- Sự kiện đến từ luồng của `SystemEvents` nên được chuyển về luồng UI và gộp lại (Windows bắn nhiều sự kiện liên tiếp khi đổi chủ đề).
- Chỉ đăng ký khi đang `FollowWindows` hoặc đang hiển thị `HighContrast`; chọn `Light`/`Dark` (bằng `Apply` hay `Toggle`) là **huỷ đăng ký**.
- Không đọc được registry (Windows cũ, bị chặn quyền) thì coi là Light.

Cách hoạt động: `ThemeManager` thêm dictionary chủ đề vào **cuối** `Application.Resources.MergedDictionaries` (thay bản cũ nếu có), rồi thêm lại dictionary màu tuỳ biến sau cùng. Bản Light đã merge sẵn trong `Generic/Style.xaml`. Áp cho riêng một cửa sổ: `ThemeManager.Apply(window.Resources, ThemeMode.Dark)`.

## 2. Quy tắc đặt tên khoá màu

| Tiền tố | Nghĩa | Ví dụ |
|---|---|---|
| `C_` | **Màu đặc**: alpha = FF, phủ kín nền bên dưới. | `C_TextPrimaryBrush`, `C_AccentColor` |
| `Col_` | **Màu pha**: có alpha < FF (hoặc là lớp phủ), trộn với nền bên dưới. | `Col_OverlayBrush`, `Col_FillHoverBrush` |

- Mỗi màu có **hai khoá**: `…Color` (`System.Windows.Media.Color`, dùng cho `SolidColorBrush Color=`, `GradientStop`, `ColorAnimation`, `DropShadowEffect`) và `…Brush` (`SolidColorBrush`, dùng cho `Background`, `Foreground`, `BorderBrush`, `Fill`, ...).
- Tên luôn là **tên ngữ nghĩa** (công dụng), không bao giờ là mã hex. Nhờ vậy không trùng với khoá hex cũ (`Col_FFFFFF`, `C_000000`, ...): ở bảng cũ, tiền tố nói **kiểu** (Col_ = Brush, C_ = Color); ở bảng mới, tiền tố nói **đặc hay pha** và hậu tố nói kiểu.
- Trong C#, dùng hằng `ColorKeys` (tên gốc) và `ColorKeys.BrushKey(...)` / `ColorKeys.ColorKey(...)` để ghép khoá, tránh gõ sai chuỗi.
- Luôn tham chiếu bằng `{DynamicResource …}` (hoặc `SetResourceReference` trong code) để đổi được chủ đề và màu tuỳ biến lúc chạy.

```xml
<Border Background="{DynamicResource C_SurfaceBackgroundBrush}" BorderBrush="{DynamicResource Col_StrokeSubtleBrush}">
    <TextBlock Foreground="{DynamicResource C_TextSecondaryBrush}" Text="Mô tả" />
</Border>
<Border.Effect>
    <DropShadowEffect Color="{DynamicResource C_ShadowColor}" Opacity="0.25" />
</Border.Effect>
```

```csharp
border.SetResourceReference(Border.BackgroundProperty, ColorKeys.BrushKey(ColorKeys.PopupBackground)); // "C_PopupBackgroundBrush"
```

## 3. Bảng màu (37 màu đặc `C_`, 26 màu pha `Col_`; mỗi màu 2 khoá → 126 khoá)

Cột HighContrast ghi tên thuộc tính `SystemColors` khi màu lấy từ hệ thống (đọc lúc nạp dictionary). Màu "suy ra" được tính từ màu gốc bằng cùng thuật toán với `ThemeManager.SetColor` (xem mục 5).

### Nền / bề mặt

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_WindowBackground` (`ColorKeys.WindowBackground`) | Nền cửa sổ / ứng dụng | `#FFFFFFFF` | `#FF202020` | `WindowColor` |
| `C_SurfaceBackground` (`ColorKeys.SurfaceBackground`) | Nền control (TextBox, Button, ComboBox...) | `#FFFFFFFF` | `#FF2B2B2B` | `WindowColor` |
| `C_SurfaceHover` (`ColorKeys.SurfaceHover`) | Nền control khi rê chuột | `#FFF0F0F0` | `#FF3A3A3A` | `WindowColor` |
| `C_SurfacePressed` (`ColorKeys.SurfacePressed`) | Nền control khi nhấn | `#FFE0E0E0` | `#FF454545` | `WindowColor` |
| `C_SurfaceAlt` (`ColorKeys.SurfaceAlt`) | Nền phụ (Snackbar, popup ComboBox, rãnh cuộn) | `#FFF9F9F9` | `#FF272727` | `WindowColor` |
| `C_PopupBackground` (`ColorKeys.PopupBackground`) | Nền popup / menu / flyout | `#FFFFFFFF` | `#FF2B2B2B` | `WindowColor` |
| `C_TitleBarBackground` (`ColorKeys.TitleBarBackground`) | Nền thanh tiêu đề | `#FFA4DFE9` | `#FF2D3236` | `WindowColor` |
| `C_TitleBarAreaBackground` (`ColorKeys.TitleBarAreaBackground`) | Nền vùng thanh tiêu đề mở rộng | `#FFD3E3FD` | `#FF212D3B` | `WindowColor` |
| `C_DisabledBackground` (`ColorKeys.DisabledBackground`) | Nền control bị vô hiệu | `#FFF5F5F5` | `#FF262626` | `WindowColor` |
| `C_InverseBackground` (`ColorKeys.InverseBackground`) | Nền đảo màu (ToolTip, nút link khi rê) | `#FF2C2C2C` | `#FF3A3A3A` | `InfoColor` |

### Chữ

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_TextPrimary` (`ColorKeys.TextPrimary`) | Chữ chính | `#FF2B2B2B` | `#FFF3F3F3` | `WindowTextColor` |
| `C_TextSecondary` (`ColorKeys.TextSecondary`) | Chữ phụ / mô tả / icon phụ | `#FF6E6E6E` | `#FFB3B3B3` | `WindowTextColor` |
| `C_TextTertiary` (`ColorKeys.TextTertiary`) | Chữ gợi ý (placeholder, watermark) | `#FF8A8A8A` | `#FF8A8A8A` | `GrayTextColor` |
| `C_TextDisabled` (`ColorKeys.TextDisabled`) | Chữ khi bị vô hiệu | `#FFA0A0A0` | `#FF6E6E6E` | `GrayTextColor` |
| `C_TextOnAccent` (`ColorKeys.TextOnAccent`) | Chữ/icon trên nền màu nhấn hoặc nền trạng thái *(suy ra)* | `#FFFFFFFF` | `#FFFFFFFF` | `HighlightTextColor` |
| `C_InverseText` (`ColorKeys.InverseText`) | Chữ trên nền đảo màu | `#FFFFFFFF` | `#FFFFFFFF` | `InfoTextColor` |
| `C_Link` (`ColorKeys.Link`) | Liên kết | `#FF0067C0` | `#FF60CDFF` | `HotTrackColor` |

### Viền / đường kẻ

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_Border` (`ColorKeys.Border`) | Viền control | `#FFCCCCCC` | `#FF4A4A4A` | `WindowTextColor` |
| `C_BorderStrong` (`ColorKeys.BorderStrong`) | Viền đậm (CheckBox, RadioButton, rãnh Slider) | `#FF7A7A7A` | `#FF9A9A9A` | `WindowTextColor` |
| `C_BorderDisabled` (`ColorKeys.BorderDisabled`) | Viền khi bị vô hiệu | `#FFD0D0D0` | `#FF3A3A3A` | `GrayTextColor` |
| `C_Separator` (`ColorKeys.Separator`) | Đường kẻ phân cách | `#FFE0E0E0` | `#FF3A3A3A` | `WindowTextColor` |
| `C_WindowBorder` (`ColorKeys.WindowBorder`) | Viền cửa sổ | `#FF262E2F` | `#FF3A3A3A` | `WindowTextColor` |
| `C_FocusIndicator` (`ColorKeys.FocusIndicator`) | Khung focus bàn phím | `#FF3D8FE0` | `#FF6CB4F5` | `HighlightColor` |

### Màu nhấn

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_Accent` (`ColorKeys.Accent`) | Màu nhấn | `#FFFF6B6B` | `#FFFF6B6B` | `HighlightColor` |
| `C_AccentHover` (`ColorKeys.AccentHover`) | Màu nhấn khi rê chuột *(suy ra)* | `#FFFF8181` | `#FFFF8181` | `HotTrackColor` |
| `C_AccentPressed` (`ColorKeys.AccentPressed`) | Màu nhấn khi nhấn *(suy ra)* | `#FFD95B5B` | `#FFD95B5B` | `HighlightColor` |
| `C_AccentLight` (`ColorKeys.AccentLight`) | Màu nhấn sáng *(suy ra)* | `#FFFF9797` | `#FFFF9797` | `HotTrackColor` |
| `C_AccentDark` (`ColorKeys.AccentDark`) | Màu nhấn tối *(suy ra)* | `#FFBF5050` | `#FFBF5050` | `HighlightColor` |
| `Col_AccentSubtle` (`ColorKeys.AccentSubtle`) | Màu nhấn pha 15% (nền item được chọn nhẹ) *(suy ra)* | `#26FF6B6B` | `#26FF6B6B` | `WindowColor` |
| `Col_AccentMedium` (`ColorKeys.AccentMedium`) | Màu nhấn pha 40% (dải chọn, hiệu ứng) *(suy ra)* | `#66FF6B6B` | `#66FF6B6B` | `HighlightColor` |

### Trạng thái

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_Success` (`ColorKeys.Success`) | Thành công | `#FF4CAF50` | `#FF4CAF50` | `#FF3FF23F` |
| `C_Info` (`ColorKeys.Info`) | Thông tin | `#FF03A9F4` | `#FF03A9F4` | `#FF1AEBFF` |
| `C_Warning` (`ColorKeys.Warning`) | Cảnh báo (khoá cũ: Caution) | `#FFFF9800` | `#FFFF9800` | `#FFFFFF00` |
| `C_Error` (`ColorKeys.Error`) | Lỗi (khoá cũ: Danger) | `#FFF44336` | `#FFF44336` | `#FFFF4D4D` |
| `Col_SuccessSubtle` (`ColorKeys.SuccessSubtle`) | Nền nhạt cho thông báo thành công *(suy ra)* | `#264CAF50` | `#334CAF50` | `WindowColor` |
| `Col_InfoSubtle` (`ColorKeys.InfoSubtle`) | Nền nhạt cho thông báo thông tin *(suy ra)* | `#2603A9F4` | `#3303A9F4` | `WindowColor` |
| `Col_WarningSubtle` (`ColorKeys.WarningSubtle`) | Nền nhạt cho cảnh báo *(suy ra)* | `#26FF9800` | `#33FF9800` | `WindowColor` |
| `Col_ErrorSubtle` (`ColorKeys.ErrorSubtle`) | Nền nhạt cho lỗi *(suy ra)* | `#26F44336` | `#33F44336` | `WindowColor` |

### Vùng chọn

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_SelectionBackground` (`ColorKeys.SelectionBackground`) | Nền vùng chọn | `#FF559CE4` | `#FF3D7CC9` | `HighlightColor` |
| `C_SelectionText` (`ColorKeys.SelectionText`) | Chữ trong vùng chọn | `#FFFFFFFF` | `#FFFFFFFF` | `HighlightTextColor` |
| `Col_SelectionHighlight` (`ColorKeys.SelectionHighlight`) | Vùng chọn pha 25% *(suy ra)* | `#40559CE4` | `#403D7CC9` | `HighlightColor` |

### Hiệu ứng

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_Shadow` (`ColorKeys.Shadow`) | Màu bóng đổ (DropShadowEffect, độ mờ đặt bằng Opacity) | `#FF000000` | `#FF000000` | `#FF000000` |

### Cố định (không theo Light/Dark)

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `C_StaticWhite` (`ColorKeys.StaticWhite`) | Trắng cố định (chữ của Appearance=Dark) | `#FFFFFFFF` | `#FFFFFFFF` | `ControlTextColor` |
| `C_StaticBlack` (`ColorKeys.StaticBlack`) | Đen cố định (chữ của Appearance=Light) | `#FF000000` | `#FF000000` | `ControlTextColor` |
| `Col_StaticDarkFill` (`ColorKeys.StaticDarkFill`) | Nền Button Appearance=Dark | `#72000000` | `#72000000` | `ControlColor` |
| `Col_StaticDarkFillHover` (`ColorKeys.StaticDarkFillHover`) | Nền Button Appearance=Dark khi rê | `#62000000` | `#62000000` | `ControlColor` |
| `Col_StaticDarkFillPressed` (`ColorKeys.StaticDarkFillPressed`) | Nền Button Appearance=Dark khi nhấn | `#52000000` | `#52000000` | `ControlColor` |
| `Col_StaticDarkTextPressed` (`ColorKeys.StaticDarkTextPressed`) | Chữ Button Appearance=Dark khi nhấn | `#C5FFFFFF` | `#C5FFFFFF` | `ControlTextColor` |
| `Col_StaticLightFill` (`ColorKeys.StaticLightFill`) | Nền Button Appearance=Light | `#B3FFFFFF` | `#B3FFFFFF` | `ControlColor` |
| `Col_StaticLightFillHover` (`ColorKeys.StaticLightFillHover`) | Nền Button Appearance=Light khi rê/nhấn | `#F3FFFFFF` | `#F3FFFFFF` | `ControlColor` |
| `Col_StaticLightTextPressed` (`ColorKeys.StaticLightTextPressed`) | Chữ Button Appearance=Light khi nhấn | `#BE000000` | `#BE000000` | `ControlTextColor` |

### Lớp phủ tô (pha alpha)

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `Col_Transparent` (`ColorKeys.Transparent`) | Trong suốt nhưng vẫn nhận chuột (hit-test) | `#00FFFFFF` | `#00FFFFFF` | `#00FFFFFF` |
| `Col_Overlay` (`ColorKeys.Overlay`) | Lớp phủ che nội dung (dialog, loading) | `#80000000` | `#99000000` | `#CC000000` |
| `Col_FillSubtle` (`ColorKeys.FillSubtle`) | Tô nhẹ (nền item trong suốt, nút trong suốt) | `#0A000000` | `#0DFFFFFF` | `WindowColor` |
| `Col_FillHover` (`ColorKeys.FillHover`) | Tô khi rê chuột lên item trong suốt | `#14000000` | `#15FFFFFF` | `WindowColor` |
| `Col_FillPressed` (`ColorKeys.FillPressed`) | Tô khi nhấn item trong suốt | `#1F000000` | `#1FFFFFFF` | `WindowColor` |
| `Col_FillStrong` (`ColorKeys.FillStrong`) | Tô đậm (thanh cuộn, mũi tên cuộn) | `#72000000` | `#8BFFFFFF` | `WindowTextColor` |

### Lớp bề mặt bán trong suốt

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `Col_Layer` (`ColorKeys.Layer`) | Lớp bề mặt (Card, ToggleButton, ComboBox, StatusBar) | `#B3FFFFFF` | `#0DFFFFFF` | `WindowColor` |
| `Col_LayerHover` (`ColorKeys.LayerHover`) | Lớp bề mặt khi rê chuột | `#80F9F9F9` | `#15FFFFFF` | `WindowColor` |
| `Col_LayerPressed` (`ColorKeys.LayerPressed`) | Lớp bề mặt khi nhấn / bị vô hiệu | `#4DF9F9F9` | `#08FFFFFF` | `WindowColor` |

### Viền pha alpha

| Tên gốc (`ColorKeys`) | Công dụng | Light | Dark | HighContrast |
|---|---|---|---|---|
| `Col_StrokeSubtle` (`ColorKeys.StrokeSubtle`) | Viền mờ (Card, Snackbar, nút) | `#0F000000` | `#12FFFFFF` | `WindowTextColor` |
| `Col_StrokeDefault` (`ColorKeys.StrokeDefault`) | Viền thường (ToolTip, popup) | `#33000000` | `#33FFFFFF` | `WindowTextColor` |
| `Col_StrokeStrong` (`ColorKeys.StrokeStrong`) | Viền đậm pha alpha | `#66000000` | `#66FFFFFF` | `WindowTextColor` |

Ghi chú HighContrast: chế độ tương phản cao của Windows không dùng độ trong suốt, nên phần lớn khoá `Col_` ở bản HighContrast là màu đặc của hệ thống; riêng `Col_Overlay`/`Col_Transparent` giữ alpha. Màu trạng thái (Success/Info/Warning/Error) không có trong `SystemColors` nên dùng màu sáng cố định.

`Generic/Color.xaml` nay chỉ còn bảng mẫu màu Material cố định `Palette*Color` (ví dụ `PaletteBlueColor`) để chọn làm màu nhấn; chúng không phải màu giao diện nên không đổi theo chủ đề.

## 4. Khoá cũ (obsolete) → khoá mới

Mọi khoá màu cũ **vẫn tồn tại** trong cả ba bản chủ đề, mang đúng giá trị của khoá mới tương ứng **trong chủ đề đó** (nên nay đều đổi theo Light/Dark/HighContrast, kể cả các khoá hex trước đây chỉ có giá trị Light) và cũng đổi theo `ThemeManager.SetColor`. Kiểu giữ nguyên (khoá cũ là Brush thì vẫn là Brush). Code mới **không** dùng các khoá này; mọi template trong thư viện đã chuyển sang khoá mới.

Lưu ý: khoá hex cũ giờ là tên lịch sử, không còn đúng mã màu. Ví dụ `Col_E4000000` (chữ chính) ở bản Dark là `#FFF3F3F3`; `Col_FFFFFF` (chữ trên nền nhấn) ở bản HighContrast là `HighlightTextColor`.

| Khoá mới (tên gốc) | Khoá cũ trỏ tới |
|---|---|
| `C_WindowBackground` | `WindowBackgroundColor`, `WindowBackground`, `SystemColorWindowColor`, `ApplicationBackgroundColor`, `ApplicationBackgroundBrush` |
| `C_SurfaceBackground` | `ControlBackgroundColor`, `ControlBackground`, `BackgroundBrushShare`, `C_F3FFFFFF`, `Col_F3FFFFFF`, `SystemColorButtonFaceColor`, `ButtonBackground` |
| `C_SurfaceHover` | `ControlBackgroundPointerOverColor`, `ControlBackgroundPointerOver`, `MouseOverBackgroundBrush`, `ButtonBackgroundPointerOver` |
| `C_SurfacePressed` | `ControlBackgroundPressedColor`, `ControlBackgroundPressed`, `Col_D0D0D0`, `ButtonBackgroundPressed` |
| `C_SurfaceAlt` | `Col_F9F9F9` |
| `C_PopupBackground` | `PopupBackgroundColor`, `PopupBackground`, `ControlLightColor` |
| `C_TitleBarBackground` | `TitleBarBackgroundColor`, `TitleBarBackground` |
| `C_TitleBarAreaBackground` | `TitleBarAreaBackgroundColor`, `TitleBarAreaBackground` |
| `C_DisabledBackground` | `ControlDisabledBackgroundColor`, `ControlDisabledBackground`, `DisabledBackgroundBrush`, `ButtonBackgroundDisabled` |
| `C_InverseBackground` | `C_2D3236`, `Col_2D3236`, `Col_2C2C2C` |
| `C_TextPrimary` | `ControlForegroundColor`, `ControlForeground`, `WindowForegroundColor`, `WindowForeground`, `MessageBoxForeground`, `C_2B2B2B`, `Col_2B2B2B`, `C_000000`, `Col_000000`, `Col_E4000000`, `TextFillColorLightInverse`, `TextFillColorLightInverseBrush`, `TextFillColorDarkPrimary`, `TextFillColorDarkPrimaryBrush`, `SystemColorWindowTextColor`, `SystemColorButtonTextColor`, `ButtonForeground` |
| `C_TextSecondary` | `ControlForegroundSecondaryColor`, `ControlForegroundSecondary`, `GlyphColor`, `C_A6A6A6`, `Col_A6A6A6`, `C_BE000000`, `Col_BE000000`, `Col_9E000000`, `TextFillColorDarkSecondary`, `TextFillColorDarkSecondaryBrush`, `ButtonForegroundPressed` |
| `C_TextTertiary` | `ControlPlaceholderForegroundColor`, `ControlPlaceholderForeground`, `MaskedPromptBrush`, `TextFillColorDarkTertiary` |
| `C_TextDisabled` | `ControlDisabledForegroundColor`, `ControlDisabledForeground`, `DisabledForegroundBrush`, `Col_5DFFFFFF`, `Col_5C000000`, `TextFillColorLightDisabled`, `TextFillColorLightDisabledBrush`, `TextFillColorDarkDisabled`, `SystemColorGrayTextColor`, `ButtonForegroundDisabled` |
| `C_TextOnAccent` | `AccentForegroundColor`, `AccentForeground`, `C_FFFFFF`, `Col_FFFFFF`, `TextFillColorDarkInverse`, `AccentButtonForegroundPointerOver`, `AccentButtonForeground` |
| `C_InverseText` | `TextFillColorLightPrimary`, `TextFillColorLightPrimaryBrush`, `TextFillColorLightSecondary`, `TextFillColorLightSecondaryBrush`, `TextFillColorLightTertiary`, `TextFillColorLightTertiaryBrush` |
| `C_Link` | `SystemColorHotlightColor` |
| `C_Border` | `ControlBorderColor`, `ControlBorderBrush`, `DefaultBorderBrush` |
| `C_BorderStrong` | `ControlBorderColorStrong`, `ControlBorderBrushStrong`, `DataGridBorderColor`, `DataGridBorderBrush`, `C_808080`, `Col_808080` |
| `C_BorderDisabled` | `ControlDisabledBorderColor`, `ControlDisabledBorderBrush`, `DisabledBorderBrush`, `ButtonBorderBrushDisabled` |
| `C_Separator` | `SeparatorColor`, `SeparatorBrush`, `Col_E0E0E0` |
| `C_WindowBorder` | `WindowBorderColor`, `WindowBorderBrush` |
| `C_FocusIndicator` | `ControlFocusIndicatorColor`, `ControlFocusIndicatorBrush`, `C_87FFFFFF`, `Col_87FFFFFF`, `KeyboardFocusBorderColor`, `KeyboardFocusBorderColorBrush`, `C_ABCFF2`, `Col_ABCFF2` |
| `C_Accent` | `AccentColor`, `AccentBrush`, `ControlBorderColorPointerOver`, `ControlBorderBrushPointerOver`, `ControlBorderColorFocused`, `ControlBorderBrushFocused`, `DataGridRowAccentColor`, `DataGridRowAccent`, `MouseOverBorderBrush`, `PrimaryBrush`, `SecondaryBorderBrush`, `C_212D3B`, `Col_212D3B`, `C_D6B4FD`, `Col_D6B4FD`, `Col_B6F6F0`, `SystemAccentColor`, `AccentButtonBackground` |
| `C_AccentHover` | `DataGridRowAccentHoverColor`, `DataGridRowAccentHover`, `ControlMouseOverColor`, `C_80b9ee`, `Col_80b9ee`, `C_FFEE32`, `Col_FFEE32`, `AccentButtonBackgroundPointerOver` |
| `C_AccentPressed` | `DataGridRowAccentDarkColor`, `DataGridRowAccentDark`, `DataGridRowSelectedEndColor`, `DataGridRowSelectedEnd`, `ControlPressedColor`, `AccentButtonBackgroundPressed` |
| `C_AccentLight` | `AccentColorLight`, `AccentBrushLight`, `ControlMediumColor`, `SystemAccentColorSecondary` |
| `C_AccentDark` | `AccentColorDark`, `AccentBrushDark`, `ControlDarkColor`, `SystemAccentColorTertiary` |
| `C_Success` | `SuccessColor`, `SuccessBrush`, `C_4CAF50`, `Col_4CAF50` |
| `C_Info` | `InfoColor`, `InfoBrush`, `C_03A9F4`, `Col_03A9F4` |
| `C_Warning` | `CautionColor`, `CautionBrush`, `C_FF9800`, `Col_FF9800` |
| `C_Error` | `DangerColor`, `DangerBrush`, `C_F44336`, `Col_F44336` |
| `C_SelectionBackground` | `ControlSelectionColor`, `ControlSelectionBrush`, `C_559ce4`, `Col_559ce4`, `SystemColorHighlightColor` |
| `C_SelectionText` | `ControlSelectionForegroundColor`, `ControlSelectionForeground`, `SystemColorHighlightTextColor` |
| `Col_Transparent` | `C_00FFFFFF`, `Col_00FFFFFF`, `ControlFillColorTransparentBrush` |
| `Col_Overlay` | `OverlayColor`, `OverlayBrush`, `DarkOpacityBrush`, `C_B31E1E1E`, `Col_80000000` |
| `Col_FillSubtle` | `ControlSubtleBackgroundColor`, `ControlSubtleBackground`, `C_0FFFFFFF`, `ControlFillColorDefault`, `ControlFillColorDefaultBrush`, `Col_0BFFFFFF`, `Col_0DFFFFFF`, `Col_0FFFFFFF`, `Col_12FFFFFF`, `Col_06000000`, `Col_09000000` |
| `Col_FillHover` | `ControlHighlightBackgroundColor`, `ControlHighlightBackground`, `C_15FFFFFF`, `Col_15FFFFFF` |
| `Col_FillPressed` | `Col_19000000`, `Col_28FFFFFF`, `Col_18000000` |
| `Col_FillStrong` | `C_77000000`, `Col_77000000`, `C_8BFFFFFF`, `Col_8BFFFFFF`, `C_62000000`, `Col_62000000`, `C_52000000`, `Col_52000000`, `C_72000000`, `Col_72000000`, `ControlStrongFillColorDark`, `ScrollBarThumbFill` |
| `Col_Layer` | `C_B3FFFFFF`, `Col_B3FFFFFF`, `ControlStrongFillColorLight` |
| `Col_LayerHover` | `Col_80F9F9F9` |
| `Col_LayerPressed` | `Col_4DF9F9F9` |
| `Col_StrokeSubtle` | `Col_0F000000`, `ControlElevationBorderBrush`, `AccentControlElevationBorderBrush` |
| `Col_StrokeDefault` | `PopupBorderColor`, `PopupBorderBrush`, `C_66757575`, `Col_66757575`, `Col_33000000`, `Col_37000000`, `CircleElevationBorderBrush` |
| `Col_AccentMedium` | `DataGridRowSelectedStartColor`, `DataGridRowSelectedStart` |
| `Col_StaticDarkTextPressed` | `C_C5FFFFFF`, `Col_C5FFFFFF` |

`ApplicationBackgroundBrush` là khoá mới thêm làm alias của `C_WindowBackground` (trước đây `WindowBackdrop` tìm khoá này nhưng không có ở đâu).

Một số chỗ trong template không ánh xạ thẳng theo bảng trên mà theo ngữ cảnh (ghi trong comment đầu mỗi file XAML), ví dụ: `Button` `Appearance=Primary` dùng `C_Accent*`/`C_TextOnAccent`; `Appearance=Dark`/`Light` dùng nhóm `Static` (màu cố định, không đổi theo chủ đề); `ToolTip` dùng `C_InverseText`; `ToggleButton` đang bật dùng màu nhấn.

## 5. Màu tuỳ biến (Custom Color)

```csharp
using System.Windows.Media;
using Contellation.Custom.Themes;

// Đổi màu nhấn: hover/pressed/sáng/tối, chữ trên nền nhấn, Col_AccentSubtle/Col_AccentMedium tự suy ra.
ThemeManager.SetAccentColor(Color.FromRgb(0x00, 0x78, 0xD4));

// Đổi một màu bất kỳ: tên gốc, khoá có hậu tố hoặc khoá cũ đều được.
ThemeManager.SetColor(ColorKeys.WindowBackground, Color.FromRgb(0xF7, 0xF9, 0xFC));
ThemeManager.SetColor("C_TextPrimaryBrush", Colors.Black);
ThemeManager.SetColor(ColorKeys.Overlay, Color.FromArgb(0x99, 0x10, 0x20, 0x40)); // Col_: màu pha nên có alpha

ThemeManager.Apply(ThemeMode.Dark);   // màu tuỳ biến vẫn giữ khi đổi chủ đề

Color? current = ThemeManager.GetColor(ColorKeys.AccentHover); // màu đang hiển thị (đã tính tuỳ biến + chủ đề)
ThemeManager.ResetColor(ColorKeys.WindowBackground);              // bỏ một màu
ThemeManager.ResetAllColors();                                     // bỏ hết, quay về bảng màu chủ đề
ThemeManager.ColorsChanged += (_, _) => { /* cập nhật UI chọn màu */ };
```

Lưu / nạp bộ màu (`ColorScheme`, JSON bằng `System.Text.Json` có sẵn trong .NET):

```csharp
ColorScheme scheme = ThemeManager.ExportColorScheme("Xanh công ty"); // màu tuỳ biến hiện tại + chế độ chủ đề
scheme.Save(Path.Combine(appData, "colors.json"));

ThemeManager.ApplyColorScheme(ColorScheme.Load(path));              // thay toàn bộ màu tuỳ biến (+ đổi chế độ nếu file có Mode)
ThemeManager.ApplyColorScheme(scheme, applyMode: false);            // chỉ màu, giữ chế độ hiện tại

var custom = new ColorScheme { Name = "Tím", Mode = ThemeMode.FollowWindows }
    .SetColor(ColorKeys.Accent, Color.FromRgb(0x7B, 0x3F, 0xE4));
string json = custom.ToJson();
```

```json
{
  "Name": "Xanh công ty",
  "Mode": "FollowWindows",
  "Colors": {
    "C_Accent": "#FF0078D4",
    "C_WindowBackground": "#FFF7F9FC"
  }
}
```

Quy tắc:

- Màu đặt **trực tiếp** luôn thắng màu **suy ra**. Ví dụ đặt `C_Accent` rồi đặt riêng `C_AccentHover` thì hover dùng màu đã đặt.
- Màu suy ra: `C_Accent` → `C_AccentHover` (trộn 15% trắng), `C_AccentPressed` (15% đen), `C_AccentLight` (30% trắng), `C_AccentDark` (25% đen), `C_TextOnAccent` (trắng, hoặc `#1B1B1B` nếu nền sáng: YIQ ≥ 186), `Col_AccentSubtle` (alpha 0x26), `Col_AccentMedium` (alpha 0x66); `C_Success/Info/Warning/Error` → `Col_*Subtle` (alpha 0x26, bản Dark 0x33); `C_SelectionBackground` → `Col_SelectionHighlight` (alpha 0x40).
- Màu tuỳ biến áp cho **mọi** chủ đề (kể cả HighContrast, vì người dùng chủ động chọn). Muốn bộ màu riêng cho từng chủ đề: nghe `ThemeChanged` rồi `ApplyColorScheme` bộ tương ứng.
- Khoá cũ trỏ tới khoá đã đổi cũng đổi theo (ví dụ `SetAccentColor` đổi cả `AccentBrush`, `PrimaryBrush`, `Col_D6B4FD`, ...).
- Cách hoạt động: màu tuỳ biến nằm trong một `ResourceDictionary` riêng merge **sau cùng**; mỗi lần đổi màu/chủ đề dictionary này được dựng lại (gỡ rồi thêm, để WPF chắc chắn cập nhật mọi `DynamicResource`).
- Khoá không thuộc bảng màu → `ArgumentException`. Gọi từ luồng khác được (tự chuyển về luồng UI).

Tự thêm màu riêng của ứng dụng (ngoài bảng chuẩn): khai báo khoá mới trong `App.xaml` **sau** dictionary của thư viện, theo cùng quy tắc `C_`/`Col_` và luôn tham chiếu bằng `DynamicResource`.

## 6. Thay đổi so với bản cũ

- **Thêm:** bảng màu chuẩn `C_*`/`Col_*` (ba bản `Theme.*.xaml` cùng tập khoá), `ThemeMode` (`FollowWindows`), `ThemeManager.CurrentMode`, `Apply(ThemeMode)`, `GetSystemTheme()`, `SetColor`/`SetAccentColor`/`ResetColor`/`ResetAllColors`/`GetColor`/`CustomColors`/`ColorsChanged`, `ColorScheme` (JSON), `ColorKeys`.
- **Không vỡ API:** `Apply(ApplicationTheme)`, `Apply(ResourceDictionary, ApplicationTheme)`, `Toggle()`, `CurrentTheme`, `ThemeChanged`, `GetThemeUri` giữ nguyên. Mọi khoá màu cũ vẫn còn (alias, mục 4).
- **Thay đổi hiển thị** (cố ý, để mọi control thống nhất một bảng màu):
  - Màu "đã chọn/đang bật" thống nhất theo màu nhấn: `ToggleButton` đang bật, `CheckBox`/`RadioButton` đã chọn, nút `Primary` (trước là tím `#D6B4FD`/vàng `#FFEE32`), nút kéo `Slider` (trước đen), dải hàng `DataGrid` (trước tím-xanh `#7381F9`/`#211AA9`).
  - Chữ phụ `C_TextSecondary` đậm hơn (`#6E6E6E`, trước `#A6A6A6`) cho dễ đọc; viền đậm `C_BorderStrong` nhạt hơn (`#7A7A7A`, trước `#2D3236`); khung focus `C_FocusIndicator` đậm hơn (`#3D8FE0`, trước `#ABCFF2`).
  - Khoá hex cũ nay đổi theo chủ đề (trước đa số chỉ có giá trị Light), nên ở Dark/HighContrast các control dùng chúng hết bị "nền trắng / chữ đen".
  - `Button` `Appearance=Dark`/`Light` là màu cố định (nhóm `Static`) ở cả Light lẫn Dark (trước bản Dark ghi đè thành trắng mờ). Viền trắng của nút Info/Danger/Success/Caution đổi thành viền mờ `Col_StrokeSubtle`.
  - Sửa lỗi kèm theo: `ToggleButton` đang bật + bị vô hiệu dùng màu nền làm màu chữ (chữ biến mất); mũi tên `SplitButton` màu trắng (không thấy ở Light); `Button` `Appearance=Light` ở Dark có chữ trắng trên nền trắng; `DataGrid` trạng thái Disabled nền đỏ và icon tìm kiếm rê chuột đỏ (màu thử); `WindowBackdrop` gán `Background = null` vì tìm khoá không tồn tại; popup lọc `DataGrid` không đổi màu khi đổi chủ đề.
  - HighContrast nay lấy màu từ `SystemColors` (theo bảng tương phản cao Windows đang chọn) thay bộ màu cố định "Night Sky".

## 7. Kiểm tra trên Windows

1. `Apply(ThemeMode.Light/Dark/HighContrast)` lần lượt: mở các trang mẫu (Button các `Appearance`, ToggleButton, CheckBox, RadioButton, ComboBox, Slider, DataGrid, Calendar/DatePicker, Card/CardExpander, ToolTip, Snackbar, Toast, InfoBar, Loading, TabControl, MessageBox, Window/TitleBar) - không còn chỗ nền trắng chữ trắng / nền đen chữ đen.
2. `Apply(ThemeMode.FollowWindows)` rồi đổi **Choose your default app mode** trong Settings: ứng dụng đổi Light ↔ Dark ngay. Bật/tắt **Contrast themes** (Win+Ctrl+C hoặc Left Alt+Left Shift+Print Screen): chuyển sang/ra HighContrast; đổi giữa các bảng tương phản (Aquatic, Desert, Dusk, Night sky): màu cập nhật.
3. Sau đó `Apply(ThemeMode.Dark)`: đổi cài đặt Windows không còn ảnh hưởng (đã huỷ theo dõi).
4. `SetAccentColor(...)`: nút Primary, ToggleButton bật, CheckBox, Slider, ProgressRing, Loading, viền focus ô nhập đổi màu; hover/pressed sáng/tối hơn đúng. Đổi chủ đề: màu nhấn vẫn giữ. `ResetAllColors()`: về màu cũ.
5. `ExportColorScheme` → `Save` → khởi động lại → `ApplyColorScheme(Load(...))`: khôi phục đúng màu và chế độ.
6. Ứng dụng còn dùng khoá cũ (`AccentBrush`, `ControlForeground`, `Col_FFFFFF`, ...): vẫn hiển thị và đổi theo chủ đề / `SetColor`.
