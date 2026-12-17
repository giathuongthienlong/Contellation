# ToggleSwitch — công tắc bật/tắt

`ui:ToggleSwitch` kế thừa `ToggleButton` (`IsChecked`, `Command`, `Checked`/`Unchecked`...).

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `OnContent` | `object?` | `null` | Nhãn khi bật. |
| `OffContent` | `object?` | `null` | Nhãn khi tắt. |
| `LabelPosition` | `HorizontalPlacement` | `Right` | Nhãn nằm bên trái/phải công tắc. |

```xml
<ui:ToggleSwitch IsChecked="{Binding IsDarkMode}" OnContent="Tối" OffContent="Sáng" />
<ui:ToggleSwitch Content="Thông báo" LabelPosition="Left" />
```

Thay đổi: style tự áp qua `DefaultStyleKey`; bỏ `OverridesDefaultStyle` khỏi style mặc định; sửa đường dẫn merge `Generics/Styles.xaml` → `Generic/Style.xaml`; màu chữ theo `C_TextPrimaryBrush`. Khoá style: `DefaultUiToggleSwitchStyle`.

**Đợt rà soát controls:** toàn bộ màu đổi sang khoá chủ đề kiểu Fluent.

- Bật: nền `C_AccentBrush`, núm `C_TextOnAccentBrush`.
- Tắt: viền `C_BorderStrongBrush`, nền `Col_FillSubtleBrush`.
- Trạng thái rê chuột / nhấn dùng `C_SurfaceHoverBrush` / `C_SurfacePressedBrush` và `C_AccentLightBrush` / `C_AccentDarkBrush` (khi đang bật); trạng thái vô hiệu dùng `C_DisabledBackgroundBrush` / `C_TextDisabledBrush` / `C_BorderDisabledBrush`.

Trước đây màu cố định thiết kế cho nền tối, nên trên nền sáng gần như không thấy công tắc. **Giao diện thay đổi**: kiểm tra lại nếu ứng dụng đã tự chỉnh màu.
